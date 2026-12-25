# The base of the gorge game

Built from 2026-12-25 on, after the owner said to go on with the code and the base "until it is finished". They like the look of the
corner at the rim but are not fully sure of it, so rules, map, words and look are kept apart.

| Part | Where | Knows |
| --- | --- | --- |
| Rules | `Shared/Runtime/Gorge/` | walking, climbing, breath, the price of going up, crops, food, parcels, finds, hoist, debt, sleep, story notes, saving. No Unity |
| Map | `GorgeMap.cs` | every deck, climb, cable car, spot and turning street, in metres. The scene is made from it |
| Words | `GorgeText.cs` | everything the player reads, in Greek, by key |
| Game client | `Client/Assets/Gorge/GorgeClient.cs`, `GorgeHud.cs` | input, camera, menus. Asks the rules, never decides |
| Look | `GorgeLook.cs`, `Editor/` | parts by name (`shift/…`, `crop/…`, `find/…`, `player`), light by height and hour. Another style is another scene that fills the same names |
| Solo or shared | `GorgeLink.cs` | `IGorgeLink`: today `GorgeAlone` with a save on disk. A shared farm is a second implementation |

## What can be done today

Farm at the rim, hanging town at -16 to -34 m, the fronts at -52 m and a ledge at -78 m. Sow, water, pick, cook, eat, sleep; carry
parcels; buy and sell; pay the instalment; read notes; answer the telephones; climb ladders and ropes; ride two cable cars; send finds
up by basket. Going up costs breath from the town and colours from the fronts. Food of one's own and sleep give them back.

## What grows and what stands about

`Art/Gorge/kit.py` sculpts 46 shapes (grass, ferns, flowers, mushrooms, vines, roots, stones, crags, eight trees), each in three
finenesses: `blender -b --factory-startup -P Art/Gorge/kit.py -- <out> [kinds]`, about a minute. A copy of the result is in
`Artifacts/gorge-source/Kit` of the main checkout; pass it as `-Kit`. `Editor/GorgeField.cs` decides where the 70 thousand copies
stand and writes them to one file. `GorgeGreen` draws them, many at once, by cells of a few metres; `GorgeGreen.Rich` is how far
detail reaches and is the setting to turn down on a phone. `GorgeCrowd` moves 35 townspeople who have no part in the rules.

In the editor `GorgeGreen.Draw` has to be called before every single picture request, or the copies are missing from the picture.

## Checking it

`Art/Gorge/gorge.ps1` makes the scene and its pictures (`-Method Windows` builds the program). `Art/Gorge/play.ps1` plays the built
program: `-Mode -gorgeHands` uses each thing with real key presses, `-Mode -gorgeDay -Style farmer|courier|explorer -Days n -Speed n`
lives whole days. The sculpted hero, paper people and handset come from `Artifacts/rim-source` in the main checkout.

Heavy tests (`Tests/Gorge`) run in the xunit collection `Gorge heavy`, apart from the rest: beside them the 408 timing test starves.

## Known gaps, 2026-12-25

- The ledges far below (-68 to -78 m) are still bare rock. Houses share one plank style.
- One player. No touch controls, no phone build (the Android module is not installed), no quality levels.
- Layers 3 to 6, the ending, home improvements, shady jobs and chases are not built.
- The sound has not been heard by a person in this scene. The numbers have been balanced by an automatic player only.
