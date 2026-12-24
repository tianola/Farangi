# The coffee house on the ledge

One very small, finished piece of the cliff town, to be played and judged. The scene, the light and the program are made by
scripts; the downloaded models, the textures and everything made from them stay out of git until the owner approves the look.
A copy of the sources and of the finished files is in `Artifacts/ledge-source/` of the main checkout.

| File | Does |
| --- | --- |
| `kit.py` | planks, ropes, turned shapes, windows, washing: the shapes the others share |
| `ledge.py` | the room, the terrace, the rope lift, the coffee pot; with `export` it writes the FBX files and `layout.json` |
| `things.py` | where every downloaded object stands |
| `town.py` | the houses, the two cliffs, the bridges |
| `people.py` | the people of the town and the player's gloved hand, from the MakeHuman base mesh |
| `props.py`, `maps.py`, `tone.py` | downloaded models with real sizes, textures packed for URP, greyer colours |
| `preview.py` | quick Blender pictures of the room before Unity |
| `ledge.ps1` | runs one method of `LedgeBuild`: `Make`, `Look` or `Windows` |

To rebuild: copy `Models`, `Made`, `Textures`, `Sky` and `Scene` from `Artifacts/ledge-source/` to `Client/Assets/Ledge/`, close Unity,
then run `Art/Ledge/ledge.ps1 -Method Make` and `-Method Windows` from the repository root. The program lands in `Artifacts/Kafeneio/`.
The first Windows build compiles shaders for about 14 minutes; later ones are much shorter.

`Kafeneio.exe -ledgeBot` plays the piece from start to end and quits with 0 (`-ledgePictures <folder>` adds pictures);
`-ledgeKeys` checks the keyboard and the mouse. Licences: `Art/provenance-ledge.json`.
