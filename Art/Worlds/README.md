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

## The mix of 1, 3 and 4

`mix.py` holds the shared parts (pod houses with pointed roofs, cardboard people, telephone, lone door, posters) and borrows the rest from `cliff.py`, `retro.py` and `tale.py`. `mix_street.py`, `mix_farm.py` and `mix_deep.py` are the three pictures.

    blender -b --factory-startup -P Art/Worlds/mix.py -- <corner> <repo>/Art/Corner <out> <repo>/Art/Worlds/worldlib.py 48 street <site>

`mix_gorge.py`, `mix_ledge.py` and `mix_plot.py` are the later grey town; they share `mix_grey.py` and run the same way with `gorge`, `ledge` or `plot` in place of `street`.

`<site>` is `Artifacts/corner-source/site` in the main checkout: `player.png` (the owner's drawing) and `p0f.png` to `p6b.png`, the front and back of the seven cardboard people. They come from the owner's own site game; its `public/crowd.js` painted them at three times the size.
