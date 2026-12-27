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
