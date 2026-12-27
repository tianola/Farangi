# Handoff: the lamplighter sample ("Star")

Goal (user, 2026-12-26/27): characters and graphics must look alive, playful and studio-made. One full-quality sample first
(Ilias the lamplighter + a corner of the hanging town), shown to the user before anything spreads to other characters or levels.

User decisions so far
- Motion is mixed: code keeps feet and weight; gestures and jobs come from recorded motions with a free licence (2026-12-27).
- Style is open: he wants to see painted / cartoon with outline (/ a third way) side by side, same camera and light, and will choose.
- His ten graphics rules are applied to the corner one at a time, in order, one same-angle picture after each: procedural modelling,
  PBR materials, shadow maps, GPU instancing, emissive lamps, planar reflections, volumetric light, rain, motion blur, grading.
  Measure fps on the RX 580 after reflections, volumetric light and motion blur. Motion blur must have an off switch in the settings.

How it is built (no hand work, all scripts)
- `bash Art/Star/make.sh body|dress|things|paint|worn` rebuilds Ilias in Blender 4.5.18; `nook` rebuilds the corner; `unity` only exports.
  `Q=1` bakes at half size for quick looks. Working files go to `Artifacts/star` (not in git), models and pictures to `Client/Assets/Star/Made` (not in git).
- `Art/Star/star.ps1 Make|Look [-Styles 0,1,2]` waits for the Unity turn, builds `Made/Star.unity`, writes pictures to `Artifacts/star/unity`.
- `_StarStyle` (global shader number): 0 painted, 1 cartoon with ink, 2 storybook (paint kept, light broken along brush strokes, coloured ink).
- Shaders: `Client/Assets/Star/Shaders` (`Star.hlsl` lighting, `StarBody`, `StarEye`, `StarGlow`); fog, sky and grade are the game's own (Assets/Rim).

Known limits: Ilias 140k triangles and the corner 104k, no lighter versions yet; his lamps are placed for one pose, not hung with springs yet.
Not touched: `Client/Assets/Gorge/Cast` belongs to the characters thread. Sources and licences: `star-sources.md`.

## Paused by the user on 2026-12-27 (07:25 local). Do not continue until he says so.
Where it stopped
- First correct Unity pictures of all three styles exist (`Artifacts/star/unity/all-0..2.png`, `face-0..2.png`, 07:15 run). They have NOT been shown to him yet.
  They are too bright and too warm for the game's mood, and the raised right cuff is torn in them.
- Changed after those pictures, not seen in Unity yet: darker moon and lamps, thicker air, own grade (`Grade()` in `StarBuild.cs`), no ink on the rock,
  lamp glass drawn from both sides, one `Front` UV layer in `export.py` (the eyes looked wrong with the old layer).
- Cuffs: `sleeves_free` in `ilias_worn.py` parts arm weights from skirt weights and puts cuffs outside the sleeves. Checked only in a Blender preview, where it looks right.
  `Client/Assets/Star/Made/Ilias.fbx` is older than this last cuff fix: run `make.sh unity` first.
- The last Unity run failed with "missing Assets/Star/Made/NookWood_mask.png". The file is there; most likely `make.sh unity` was rewriting the pictures
  at the same moment. Never run the two together.
- `Art/Star/bvh.py` reads the 100STYLE recordings (world turns and places per bone). Retargeting to his skeleton has not begun.
  Useful parts, counted in quarter seconds from the start of each `_ID.bvh`: Followed 36-42, 46-52, 60-66 (looks over the shoulder);
  WalkingStickLeft 40-120 (steady stand); Depressed 30-120; Old 35-160. Starts and ends are walking in and a T-pose.
Next, once he says to resume
1. `bash Art/Star/make.sh unity`, wait for its end, then `Art/Star/star.ps1 Make`; look at the six pictures and tune the light.
2. Show him the three styles side by side and ask which one. Then motion, the ten rules in order, before/after pictures and the video.
