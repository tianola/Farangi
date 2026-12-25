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

## Checking it

`Art/Gorge/gorge.ps1` makes the scene and its pictures (`-Method Windows` builds the program). `Art/Gorge/play.ps1` plays the built
program: `-Mode -gorgeHands` uses each thing with real key presses, `-Mode -gorgeDay -Style farmer|courier|explorer -Days n -Speed n`
lives whole days. The sculpted hero, paper people and handset come from `Artifacts/rim-source` in the main checkout.

Heavy tests (`Tests/Gorge`) run in the xunit collection `Gorge heavy`, apart from the rest: beside them the 408 timing test starves.

## Known gaps, 2026-12-25

- The large world is plainer than the small corner: smooth hills, thin grass, simple rock, one kind of tree, few people.
- One player. No touch controls, no phone build (the Android module is not installed), no quality levels.
- Layers 3 to 6, the ending, home improvements, shady jobs and chases are not built.
- The sound has not been heard by a person in this scene. The numbers have been balanced by an automatic player only.
