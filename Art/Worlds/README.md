# Six other worlds

Quick Blender 5.3 scenes behind `Docs/Design/images/worlds/`. They show the owner how different the world could be; nothing here is a game asset.
They reuse the houses of `Art/Corner/sets.py` and the finished models of the corner (`Artifacts/corner-source/corner` in the main checkout).

| File | World |
| --- | --- |
| `cliff.py` `wild.py` `retro.py` `tale.py` `craft.py` `desert.py` | one world each |
| `worldlib.py` | materials, air, lights, camera and shared shapes |
| `sheet.py` | the comparison sheet: `python -I sheet.py <renders> <out>` |

One picture, from the repository root (about 25 s; 48 is the number of samples, paths must be absolute):

    blender -b --factory-startup -P Art/Worlds/wild.py -- <corner> <repo>/Art/Corner <out> <repo>/Art/Worlds/worldlib.py 48
