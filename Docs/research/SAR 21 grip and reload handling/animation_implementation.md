# Animating realistic weapon hand grips and reload animations for a bullpup (SAR-21 / AUG style) in Unity 6 URP

Research caveat: the search/fetch tools returned summarized pages; several primary pages (PMC tables, Thieme full text, ANSUR report) could not be read directly. Numbers below are only those that appeared in tool output; everything else is flagged as inference or gap. No videos were watched.

## 1. Hand biomechanics for modelling (joint ranges, DIP-PIP coupling, wrist, forearm, anthropometry)

### Takeaway
Typical active flexion is about 80 deg MCP, about 104 deg PIP, about 68 deg DIP (index), and DIP-PIP coupling measured in fist closure is about 0.75-0.77 for index/middle/ring and about 0.57 for little finger, so a "2/3" rule is a reasonable but approximate default. Wrist and forearm figures vary a lot by source; functional (task) ranges are much smaller than maximal ranges.

### Cited Findings
- Across reported studies, mean flexion for the index finger is about 80 deg at MCP, 104 deg at PIP, 68 deg at DIP; little finger about 86 / 104 / 69 deg. (Search-result summary of the PMC table; the table page itself was blocked by a captcha, so the original paper/title is unverified.) — [PMC4372184 table 3](https://pmc.ncbi.nlm.nih.gov/articles/PMC4372184/table/tbl3)
- A sensor-glove fist-closure study reported PIP-DIP coupling ratios of about 0.77 (index), 0.75 (middle, ring), 0.57 (little); PIP and DIP finish first and MCP completes the flexion. Full text not retrieved (404 on the html), so this comes from the search summary. — [Thieme 10.1055/s-0031-1271804](https://www.thieme-connect.com/products/ejournals/html/10.1055/s-0031-1271804)
- The search did not confirm a "2/3" figure from a primary source. Robotic-hand patents couple PIP and DIP by linkage/tendon, which is a design choice, not human data. — [example patent](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/8470051)
- Wrist functional range for daily tasks (n=40, electrogoniometer): about 60 deg extension, 54 deg flexion, 40 deg ulnar deviation, 17 deg radial deviation; about 40 deg flexion/extension and 40 deg combined radial-ulnar suffice for most tasks (about 70% of maximal). — [Mayo Clinic / Elsevier abstract](https://mayoclinic.elsevierpure.com/en/publications/functional-ranges-of-motion-of-the-wrist-joint/)
- Active wrist goniometer study (n=120, age 20-49): mean about 73.9 deg flexion, 65.9 deg extension, 28.3 deg ulnar, 18.6 deg radial. — [Korea Med synapse](https://synapse.koreamed.org/articles/1122791)
- Higher grip force reduced maximum wrist flexion, extension and ulnar deviation (poster, lower evidence). — [UWM poster](https://dc.uwm.edu/uwsurca/2015/Poster1/41)
- Flashcard-level "textbook" values: wrist flex/ext about 85 deg, radial about 15 deg, ulnar 30-45 deg, supination about 90 deg, pronation 80-90 deg. These conflict with each other across cards; low confidence. — [Brainscape AAOS cards](https://brainscape.com/flashcards/aaos-normal-values-8291725/packs/13631830)
- ANSUR II: 4,082 men and 1,986 women, 93 direct measurements including handlength and handbreadth; public CSVs are available; 3D scans are not public; summary report is NATICK/TR-15/007. — [US Army PHC ANSUR II overview](https://ph.health.mil/PHC%20Resource%20Library/ANSURIIDatabasesOverview.pdf), [Penn State OpenLab](https://www.openlab.psu.edu/ansur2/)

### Inferences
- For a 17-bone rig (palm, 3 per finger, 2 thumb), drive each finger with one "curl" scalar: MCP = c*~85 deg, PIP = c*~100 deg, DIP = 0.7*PIP. Clamp to the ranges above. Using 0.7 sits between the measured 0.57 (little) and 0.77 (index).
- Because the rig has only 2 thumb bones, thumb CMC/MCP/IP must be collapsed into two joints; author thumb as a hand-set pose per weapon rather than a coupled curl.
- Wrist: for sustained rifle grip use the functional ranges (about 40 deg flex/ext, 17 deg radial, 40 deg ulnar) as soft limits; exceed only briefly in reload motions.
- Derive hand scale from ANSUR II CSV means (download and compute handlength/handbreadth); I could not obtain the numbers.

### Gaps
- ANSUR II hand length/breadth/finger-length values (not retrievable via tools; compute from the public CSVs).
- Thumb CMC/MCP/IP ranges, Kapandji opposition scale, pistol-grip circumference/aperture and handguard diameters: no source found.
- A primary-source confirmation of the 2/3 DIP/PIP rule and of normal forearm pronation/supination values.

## 2. Methods for FPS viewmodel hands, grips and Unity tooling

### Takeaway
Common practice is: author per-weapon grip poses (sockets plus finger curl values stored in assets), drive arms with Two Bone IK, and optionally refine fingers with contact queries. I found no complete open-source Unity example of raycast-wrapped fingers for weapons, and no GDC transcripts retrieved.

### Cited Findings
- Animation Rigging constraints are built on the C# Animation Jobs API; Two Bone IK, Override Transform, Multi-Aim and Chain IK are provided. — [Animation Rigging 1.2 constraint list](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.2/manual/ConstraintComponents.html)
- Two Bone IK properties: Root, Mid (child of Root), Tip (child of Mid), Target, optional Hint (bend direction), Maintain Target Offset (position/rotation), Target Position Weight (0..1 stretch to reach), Target Rotation Weight, Hint Weight, overall Weight. — [Two Bone IK Constraint 1.2](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.2/manual/constraints/TwoBoneIKConstraint.html)
- Unity's pistol-stance rig blog uses Override Transform in Pivot mode to offset the weapon bone from a pistol control effector, and Multi-Aim with decreasing spine weights to distribute aim rotation. — [Unity blog: advanced animation rigging, character and props interaction](https://blog.unity.com/es/games/advanced-animation-rigging-character-and-props-interaction); see also [Procedural Poses and Motion with Animation Rigging](https://unity.com/en/resources/procedural-poses-motion-animation-rigging)
- A forum bug report says Two Bone IK may behave differently in builds vs Play Mode (anecdotal; test your build). — [Unity discussions](https://discussions.unity.com/t/animation-rigging-ik-rigs-work-in-editor-play-mode-but-break-in-a-built-executable/1514137)
- XR Hands: XRHandShape is a ScriptableObject listing finger-shape targets with tolerances (created via Assets > Create > XR > Hand Interactions > Hand Shape); XRHandPose wraps a shape plus orientation conditions; shapes can be captured from real hand data with the HandCapture sample. These are for hand-tracking recognition rather than driving a mesh, but the shape-asset idea (per-finger target values plus tolerance) maps well onto per-weapon grip assets. — [XR Hands hand shapes 1.6](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.6/manual/gestures/hand-shapes.html), [hand poses 1.6](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.6/manual/gestures/hand-poses.html)
- Forum suggestions for procedural grabs: cast rays from fingertips/joints and use distances to drive finger closing; Mecanim hand IK does not move fingers, so fingers are typically posed by animation/mask or script. — [Unity forum VR realistic hand grabbing](https://forum.unity.com/threads/vr-realistic-hand-grabbing.720893/), [Mecanim IK thread](https://discussions.unity.com/t/mecanim-ik-ik-with-hand-to-grab-objects-naturally/491731)
- Many shooters use separate first-person and third-person reload sets, FP being more detailed. — [Unity forum FPS separate animations](https://discussions.unity.com/t/fps-separate-animations/450447)
- Commercial/other-engine references exist (Advanced Finger Control for Unity on itch.io; Meta Unreal hand-pose showcase) but not verified for this use. — [Advanced Finger Control](https://chiefvalentine.itch.io/advanced-finger-control), [Meta Unreal hand pose showcase](https://developers.meta.com/horizon/documentation/unreal/unreal-sample-hand-pose-showcase)

### Inferences
- Suggested pipeline for this project: (1) GripData asset per weapon with a socket Transform per hand (rotation and position offsets), per-finger curl values (and thumb pose), and optional per-finger spread; (2) Two Bone IK on each arm with Target = socket and a Hint behind/below the elbow; (3) author curl as base, then a LateUpdate refinement: for each finger, spherecast from the proximal phalanx along the palmar side toward the gun collider and increase curl until the tip is within about 1-2 mm of the surface or the curl limit is hit; (4) blend grip weights (off hand open/closed) during reload via animation curves.
- Run finger refinement at author time (editor bake into GripData) rather than every frame if budget matters; the gun collider is static relative to the hand except during reload.
- Animation Rigging runs after Animator; if your arm IK is procedural code, keep ordering explicit (LateUpdate order) to avoid one-frame lag between gun and hand.

### Gaps
- No GDC talk or developer postmortem on FPS viewmodel grips was retrieved; no source found for how Insurgency: Sandstorm, Tarkov or Battlefield build grips.
- No GitHub repo with Unity weapon finger-wrap was found; the Unity XR Interaction Toolkit/"HandPoser" specifics were not checked.
- Unity 6000.6-specific package versions of Animation Rigging were not verified (docs read were 1.2).

## 3. Bullpup reload structure, timing and hand paths

### Takeaway
No authoritative timing for bullpup reloads or per-game animation breakdowns was found. Informal benchmarks for AR-type carbines are about 1.5-2.2 s emergency and 3-4.5 s tactical; game animations typically provide separate tactical and empty variants. Bullpup specifics (AUG release behind mag; Tavor bolt hold-open and manual charge advice) are anecdotal.

### Cited Findings
- Informal gear-blog benchmarks (AR platform, no named standard): emergency reload about 1.5-2.2 s, "good" under 2 s; tactical reload about 3.0-4.5 s (another site says under 3 s). — [Crate Club](https://crateclub.com/blogs/loadout/how-long-does-it-take-to-reload-an-assault-rifle)
- Airsoft forum anecdote: a Type 97 bullpup replica was the slowest of three rifles at about 2.6 s (low confidence). — [Airsoft Canada thread](https://mail.airsoftcanada.com/showthread.php?p=919548)
- AUG reviewers describe the support hand taking a fresh magazine while the thumb presses the magazine release behind the magazine, pulling the spent magazine and inserting the new one; a smaller release above the magazine is used for administrative unloading. — [SOFREP: Steyr AUG](https://sofrep.com/gear/steyr-aug-great-austrian-bullpup/), [Loadout Room](https://loadoutroom.com/steyr-aug-great-austrian-bullpup/)
- Tavor: bolt locks open on empty; reload is seating a magazine and pushing up with the thumb to release the bolt (as described by a reviewer); another writer says the bolt sometimes fails to lock back (mainly Tavor, per his experience) so manually charging is more reliable. — [Loadout Room Tavor](https://loadoutroom.com/bullpup-rifles-love-for-the-tavor/), [SpotterUp bullpup reload](https://spotterup.com/shooting-tip-bullpup-reload/)
- A patent notes bullpup magazines are often inserted by feel because the magwell is near the shooter's body, which motivates magwell guides. — [US9217617](https://patents.google.com/patent/US9217617)
- Games commonly ship tactical (partial mag) and empty (bolt-back plus charge) variants; empty includes the rack, tactical differs substantially (CoD: Modern Warfare example); a commercial pack lists Tactical, Quick/Emergency and Empty variants. — [MoCap Online FPS animation guide](https://mocaponline.com/blogs/mocap-news/first-person-animation-guide), [GameSpot CoD MW](https://www.gamespot.com/articles/call-of-duty-modern-warfare-lets-you-reload-while-/1100-6468208)
- Bug report example: empty and tactical reuse the same animation and ignore open bolt state. — [BI feedback T67336](https://feedback.bistudio.com/T67336)

### Inferences
- Suggested phase budget for an empty bullpup reload viewmodel (my design proposal, not sourced): tilt/cant weapon and bring support hand to magwell/pouch 0.4-0.5 s; release and strip mag 0.3-0.4 s; fetch fresh mag 0.4-0.5 s; insert and seat by feel with a tug 0.5-0.6 s; return hand and charge/bolt release 0.4-0.5 s; settle 0.2 s; total about 2.2-2.8 s. Tactical: add a stow of the partial mag for about 3.0-3.8 s total. Tune against the 1.5-2.2 s / 3-4.5 s informal benchmarks, scaling for game feel.
- Bullpup mag is behind the pistol grip, close to the body: expect the weapon to be canted/pitched up and pulled toward the chest, and the support hand to travel back under the gun rather than forward to a magwell ahead of the trigger hand. The support hand goes from the handguard backward, so the grip IK on the support hand must hand off to a free target; blend the weight to 0 smoothly and re-acquire at the handguard socket with a short ease-in.
- Keep the firing hand on the grip throughout, with finger curl on the trigger relaxed to straight (off trigger).

### Gaps
- No public mocap or animation breakdown of bullpup reloads, and no per-game durations for Insurgency: Sandstorm, Escape from Tarkov, Battlefield or CS, were found.
- SAR-21 specifics (mag release location, charging handle position, bolt hold-open behaviour) were not researched.
- No standardized training par times from a named authority.

## 4. Real-time validation of grips (contact distances, penetration, scan export)

### Takeaway
I found no sources specific to grip validation in Unity; the suggestions below are engineering inferences built on the cited contact-query idea.

### Cited Findings
- Raycast/distance from finger joints to the surface is a forum-suggested way to detect contact when closing fingers. — [Unity forum VR realistic hand grabbing](https://forum.unity.com/threads/vr-realistic-hand-grabbing.720893/)
- Unity XR Hands shapes use per-value target plus tolerance, a pattern reusable for "expected contact distance with tolerance" checks. — [XR Hands hand shapes](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.6/manual/gestures/hand-shapes.html)

### Inferences
- Contact distance: for each phalanx, sample points (joint centre and tip, offset by estimated finger radius from ANSUR-based scale) and call `Collider.ClosestPoint` on convex gun colliders or `Physics.ComputePenetration`; with a MeshCollider (non-convex), use a convex decomposition or a baked SDF, since ClosestPoint requires convex colliders (Unity API behaviour from my knowledge; verify in docs).
- Pass criteria to track: signed distance of finger pads to the grip surface about 0 to +2 mm (touching), no sample below about -1 mm (penetration), non-gripping fingers not intersecting.
- Penetration test: `Physics.ComputePenetration` between capsule colliders on each finger bone and the gun colliders; log max depth per bone per animation frame during reload playback.
- Export for review: record per-frame bone positions and min signed distances to CSV (in your existing GripShots/HoldScans folders), plus screenshots from fixed cameras; run as an editor test over each reload clip.

### Gaps
- No published validation methodology or tolerances for game viewmodel grips; thresholds above are unverified suggestions.
