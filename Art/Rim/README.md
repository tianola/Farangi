# The corner at the rim

One small corner in the direction the owner gave on 2026-12-24 (`Docs/Design/03-LOOK-AND-CAMERA.md`): a mossy balcony on the edge of
the abyss, to be played and judged. All shapes are sculpted by these scripts. The only downloads are Poly Haven photographs, which are
repainted as brush strokes. What the scripts make stays out of git; `Artifacts/rim-source/` in the main checkout holds a copy.

| File | Does |
| --- | --- |
| `paint.py`, `cards.py` | painted surfaces from the photographs; cloth, knit, leather, card and the moon |
| `clay.py` | the tools: a volume to sculpt in, tubes, turned shapes, boards |
| `stone.py`, `wood.py`, `plants.py` | the ground and the walls of the abyss, the old tree, everything that grows |
| `huts.py`, `actors.py` | crooked houses, rope rails, balcony; courier, creature, paper people, telephone |
| `rim.py` | puts it all in place, darkens what is closed in, and writes meshes, lights, walkable ground and `rim.json` |
| `rim.ps1` | runs one method of `RimBuild` in Unity: `Make`, `Look` or `Windows` |
| `play.ps1` | starts the program with its automatic player, with `-Mode -rimKeys` to check keyboard and mouse, or with `-Mode -rimCost` to time each part of the picture; `-Whole` uses the whole screen instead of a 1080p window |

To rebuild, with Unity closed, from the repository root:

1. Copy `Artifacts/rim-source/Textures` to `Client/Assets/Rim/Textures`.
2. `blender -b --factory-startup -P Art/Rim/rim.py -- <corner-source/site> Artifacts/rim-source/Made` (about two minutes; skip it if `Made` is there).
3. `Art/Rim/rim.ps1 -Method Make`, then `-Method Windows`. The program lands in `Artifacts/Gonia/`.

`RimRules.cs` holds the rules that do not depend on the look: walking, camera room, the creature's nerve, when paper moves.
Licences: `Art/provenance-rim.json`.
