# The base of the gorge game

Built from 2026-12-25 on, after the owner said to go on with the code and the base "until it is finished". They like the look of the
corner at the rim but are not fully sure of it, so rules, map, words and look are kept apart.

| Part | Where | Knows |
| --- | --- | --- |
| Rules | `Shared/Runtime/Gorge/` | walking, climbing, breath, the price of going up, crops, food, parcels, finds, hoist, debt, sleep, story notes, saving. No Unity |
| Map | `GorgeMap.cs`, `Levels/<Name>/` | every deck, slope, climb, cable car, spot and turning street, in metres. Each level adds its own part. The scenes are made from it |
| Words | `GorgeText.cs` | everything the player reads, in Greek, by key |
| Game client | `Client/Assets/Gorge/GorgeClient.cs`, `GorgeHud.cs` | input, camera, menus. Asks the rules, never decides |
| Look | `GorgeLook.cs`, `Editor/` | parts by name (`shift/…`, `crop/…`, `find/…`, `player`), light by height and hour. Another style is another scene that fills the same names |
| Solo or shared | `GorgeLink.cs` | `IGorgeLink`: `GorgeAlone` with a save on disk, `GorgeTogether` for a shared farm |
| Host of shared farms | `Server/Gorge/`, `GorgeWire.cs`, `GorgeGuest.cs` | the same rules, run by the server for up to four |
| Thumbs, detail | `GorgeTouch.cs`, `GorgeQuality.cs` | touch controls, and three levels of detail |

How to build a level, and who owns which file: section 8 of `09-GORGE-PLAN.md`. What is finished in the base and what is not: `gorge-base-handover.md`.

## What can be done today

Farm at the rim, hanging town at -16 to -34 m, the fronts at -52 m and a ledge at -78 m. Sow, water, pick, cook, eat, sleep; carry
parcels; buy and sell; pay the instalment; read notes; answer the telephones; climb ladders and ropes; ride two cable cars; send finds
up by basket. Going up costs breath from the town and colours from the fronts. Food of one's own and sleep give them back.

## Below the town

Rules in `GorgeDeep.cs`, places in `GorgeMap.cs`, shapes in `Editor/GorgeBelow.cs`.

| Height | Place | What happens | What the way up takes |
| --- | --- | --- | --- |
| -86 to -112 m | upside-down forest | animals speak with voices you know; food keeps them quiet; a lever moves the lift | sounds |
| -120 to -155 m | backstage | the moon hangs on wires; crew props, notes, a table | names, on signs and in the day line too |
| -168 m | mute sea | boats on fog; somebody with your face takes the dearest find from the basket and carries it home | faces |
| -205 m | the other farm | the same farm again, a lit house, the rope: pull it or cut it | |

The bottom takes three days at least. The moon comes down the night after somebody has first stood backstage, and the last boat
comes the night after the bell was pulled. Until then both say why they stand still. Everybody on the farm shares what was set in motion.

## A shared farm

`Server --gorge` hosts it (`--Gorge:SavePath folder`, `--urls`, default `http://127.0.0.1:5280`, socket path `/gorge`). It refuses to
listen on anything but this computer. Friends in other houses need a tunnel or a proxy that adds TLS; the client accepts plain `ws`
only for this computer. Opening it to the internet is the owner's decision and has not been made.

A farm has a code of eight letters. Each player has a secret in their own settings; the host makes a public key from it, so the
secret never reaches the others. The host runs the rules 30 times a second and sends places 15 times. The own body is walked at once
on the screen and corrected by the host; others are shown a little late. A lost line is tried again for 30 seconds and the place is
kept for 20. Farms are written every 30 seconds and when the last player leaves. In a shared farm the menu does not stop the day.

`Art/Gorge/friends.ps1` plays a whole day with two copies of the built game through the real server, and cuts the line once.
`Art/Gorge/hand-over.ps1 -To <folder>` copies the game and the host where the owner opens them; `Koini-Farma.cmd` starts the host.

## What grows and what stands about

`Art/Gorge/kit.py` sculpts 46 shapes (grass, ferns, flowers, mushrooms, vines, roots, stones, crags, eight trees), each in three
finenesses: `blender -b --factory-startup -P Art/Gorge/kit.py -- <out> [kinds]`, about a minute. A copy of the result is in
`Artifacts/gorge-source/Kit` of the main checkout; pass it as `-Kit`. `Editor/GorgeField.cs` decides where the 70 thousand copies
stand and writes them to one file. `GorgeGreen` draws them, many at once, by cells of a few metres; `GorgeGreen.Rich` is how far
detail reaches and is the setting to turn down on a phone. `GorgeCrowd` moves 35 townspeople who have no part in the rules.

In the editor `GorgeGreen.Draw` has to be called before every single picture request, or the copies are missing from the picture.

## Checking it

`Art/Gorge/gorge.ps1` makes the scenes and their pictures (`-Method MakeLevel -Level rave` only one level, `-Method Windows` builds the program). `Art/Gorge/tests.ps1` runs the tests in the editor. `Art/Gorge/play.ps1` plays the built
program: `-Mode -gorgeLevels` enters every level that has its own scene, looks for floors that are not drawn and works one handle of each kind, `-Mode -gorgeHands` uses each thing with real key presses, `-Mode -gorgeDay -Style farmer|courier|explorer|diver|runner -Days n -Speed n [-Wish cut|tug]`
lives whole days (a diver goes as deep as is open; the wish is what it does with the rope), `-Mode -gorgeThumbs` plays by touching the glass. The sculpted hero, paper people and handset come from `Artifacts/rim-source` in the main checkout.

Heavy tests (`Tests/Gorge`) run in the xunit collection `Gorge heavy`, apart from the rest: beside them the 408 timing test starves.

## Leaping, the cloth, the whistle and the names

Rules in `GorgeAir.cs` and `GorgeNames.cs`, figure in `GorgeActor.cs`, shapes in `Editor/GorgeThings.cs`.

| What | Keyboard | Gamepad | Glass |
| --- | --- | --- | --- |
| leap, and the cloth while in the air | Space | left button | «Πήδα» |
| whistle | Q | right button | «Σφύρα» |
| own eyes or close behind | V | right stick pressed | in the menu |

- A leap costs 8 breath. A long fall tips the basket. Who falls too far is caught and put back where they leapt from. Nobody dies.
- Six names hang on nails where no path leads. The tailor's can be reached by leaping, and her cloth carries one to the rest.
- Whoever takes a name down finds its owner in the town the next morning, with a trade and a gift: tailor, the cloth; roper, cheaper climbing;
  postman, five parcels and better pay; cook, coffee that warms twice as long; singer, a song from 19:00 that gives back sounds and colours; lamper, slower voices and followers.
- A whistle is answered by what is hidden nearby. Something else imitates it, a little too low.
- With all six home, the player's own name hangs at the bottom. Who has it loses no more names.
- Some days are windy, and the cloth then goes further. The shop asks for one thing a day and pays half more for it.

`GorgeAirTests` proves for the street layouts that every nail can be reached and left again.

## Money after the debt: the bench and the closed box

`GorgeHome.cs` holds both. The workbench stands at the wall of the house. Six works, each built once for the whole farm and stored as the flag `home.<id>`:

| Work | Cost | Needs | What it does |
| --- | --- | --- | --- |
| pot | 80 | | a hot coffee for each player in the chest every morning |
| barrel | 110 | | four beds are wet every morning |
| quilt | 180 | | a night without own food gives back three quarters, not half |
| window | 90 | painted window | half as much is stolen from the hoist |
| frame | 160 | pulley | the basket holds four more |
| coat | 240 | feather leaf | the way up takes a quarter less |

From the second day a man on the pier has a closed box, one a day, for about the price of an instalment. Fourteen seconds after it is taken somebody
follows in the carrier's own steps: faster than a walk (2.6 m/s against 1.9), slower than a run, and only while no player looks at him. Friends can hold him by looking.
He appears no closer than eight metres and never in plain sight; after a ride or a door he comes six seconds late. If he arrives he takes the box and 40 coins, never the farm. He is flat, so his face is always turned to the carrier.
There is no jump scare: one hears paper. The box ends with the day, when its carrier leaves, or when he takes it.

## Known gaps, 2026-12-25

- Houses share one plank style. The plants of the deep are the same 46 shapes, hung upside down.
- The song, the whistle and the cloth are made sounds that no person has heard yet.
- No phone build yet (the Android module is not installed) and no run on a phone. Touch was checked with simulated fingers on a PC.
- Two players were checked on one computer. Never over the internet, never with three or four real programs.
- After the ending the days simply go on.
- The follower is one figure with one behaviour, and the closed box has one kind of job.
- The sound has not been heard by a person in this scene. The numbers have been balanced by an automatic player only.
