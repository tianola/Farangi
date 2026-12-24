# The first realistic corner

Scripts behind the pictures the owner compares with `Docs/Design/images/targets/sheet-1-real.jpg` and
`sheet-4-first-person.jpg`. The models and textures are about 150 MB and stay out of git until the owner approves the look.
A copy of the sources and the finished files is in `Artifacts/corner-source/` of the main checkout.

| File | Does |
| --- | --- |
| `sets.py`, `handlib.py` | build the street, the farmhouse, the crops, the crate and the posed hands in Blender 5.3 |
| `car.py`, `props.py` | turn the downloaded pickup and props into FBX files with real sizes |
| `maps.py`, `maps2.py`, `sky.py`, `more.py` | fetch the textures, pack them for URP and take the sun out of the sky pictures |
| `preview.py` | draw the hands quickly in Blender before Unity |
| `corner.ps1` | run `CornerReview.Shoot`; `-Only "1830 farm-front"` picks shots, `-Phone` uses the phone settings, `-Looks all` takes the five other moods (`island rain neon film mountain`) |

To take the pictures: copy `corner/Models`, `corner/Textures` and `corner/Sky` to `Client/Assets/Corner/`, close Unity, and run
`Art/Corner/corner.ps1` from the repository root. They land in `Artifacts/corner/`.
Licences: `Art/provenance-city.json` and `Art/provenance-people.json`.
