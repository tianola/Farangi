# Build plan for parallel threads

## Before anything starts

- Step 1 (base fixes) and step 2 (.NET 10, Unity LTS, cleanup) are merged into `main`. This design was written against `20f31e1`; task 0 re-reads the file list below.
- Each thread works in its own worktree on its own branch. A Unity `Library` is about 1.6 GB and drive C: had 36 GB free on 2026-12-24, so at most four Unity worktrees at once.
- Only one thread may have the Unity editor or a batch run on a given worktree. C# can be compiled without the editor through a copy of the generated csproj.

## Order

```
0 Contracts ──┬── 1 Driving and collisions ──┐
              ├── 2 City and road view ───────┤
              ├── 3 Camera and input ─────────┤
              ├── 4 Traffic, police, chase ───┼── 9 Joining, play-through, phone run
              ├── 5 Money, jobs, debt, story ─┤
              ├── 6 HUD ──────────────────────┤
              ├── 7 Look and people ──────────┤
              ├── 8 Sound ────────────────────┤
              └── 10 Things to do ────────────┘
```

Tasks 1 to 8 and 10 do not wait for each other: each works against the stand-ins of task 0. Checks that need two real parts are in task 9. With fewer threads, the order of value is 1, 2, 3, 7 (its first corner), 5, 6, 4, 10, 8. Task 10 came last and keeps its number so that the others do not move.

**One rule prevents conflicts:** after task 0, these existing files belong to nobody until task 9. A thread that needs a line there writes it in its hand-over note, and task 9 adds it.

- **Server:** `FarmService.cs`, `GameRules.cs`, `FarmRules.cs`, `FarmData.cs`, `SaveMigrations.cs`, `Profile.cs`, `PlayerSession.cs`, `GameWorld.cs`, `Wildlife.cs`, `StorybookFarm.Server.csproj`
- **Shared:** `Contracts.cs`, `WorldCollision.cs`
- **Client:** `FarmGame.cs`, `FarmBootstrap.cs`, `FarmSession.cs`, `ClientLogic.cs`, `FarmWorld.cs`, `OpenWorldView.cs`, `WorldGen.cs`, `Atmosphere.cs`, `ModelLibrary.cs`, `AudioDirector.cs`, `CameraObstacles.cs`, `TouchControls.cs`, `FarmUi*.cs`
- **Assets:** `Art/provenance.json`

## Task 0. Contracts and seams (one thread, first)

The only task that edits the shared files. Everything it adds is off unless `Farm:Sample=true` on the server. The join reply tells the client, so the two cannot disagree.

**Wire, additive only.** Public fields, arrays, no dictionaries, as `JsonUtility` needs.

| Type | New fields |
| --- | --- |
| Join reply | `sample`, `minX`, `maxX`, `minZ`, `maxZ` |
| Move request | `yaw` (looks only), `drive[]`, up to 6 of `{int seq; float throttle, steer, brake; bool hand}` |
| Vehicle | `yaw`, `velocity`, `ackSeq`, `crates`, `farmOwned`, `driverId` |
| `FarmSnapshot` | `farmName`, `movers[]` `{id, kind, x, z, yaw, speed, mode}`, `bags[]` `{id, x, z, coins, goneAtUnixMs}`, `debt`, `story`, `offers[]` `{id, kind, pay, seconds, untilHour}` |
| Player | `cash`, `fineOwed`, `canUnstick`, `chase {mode, seen, searchLeft, arrest}`, `jobs[]` `{id, kind, parcels[]}` with parcels `{id, x, z, pay, secondsLeft, hits, done}`, `messages[]` `{id, textId, read}` (last 5) |
| Player, for 07 | `run {id, startedUnixMs, next, points}`, `medals[]` `{id, level, bestMs}`, `work {id, step, bandAt}` |
| `FarmSnapshot`, for 07 | `places[]` (found ids), `parts[]`, `dog {day, home}`, `stall {crates, coins}`, `records[]` `{id, name, ms}` |
| `debt` | `total`, `due`, `paid`, `dueDay`, `dueHour`, `extended`, `taggedPlots[]` |
| `story` | `beat`, `nowId`, `nowCount`, `nowGoal`, `todayId`, `dreamId`, `lineId`, `clockHeld` |

New actions, with the existing `FarmAction` field each one uses:

| Action | Field |
| --- | --- |
| `loadCrate`, `sellCity`, `deposit` | `amount` |
| `payDebt` | `amount`; takes cash first, then the account |
| `takeJob`, `dropJob` | `target` = offer id, job id |
| `deliver` | `target` = parcel id |
| `pickBag` | `target` = bag id |
| `readMessage` | `target` = message id |
| `pickDream` | `target` = dream id |
| `nameFarm` | `item` = name, 1 to 24 characters, cleaned like player names |
| `findPlace`, `startRun`, `workStep` | `target` = place id |
| `fillStall`, `emptyStall` | `amount`, none |
| `feedDog` | `item` |
| `leaveRun`, `openLetter`, `takeBox`, `askExtension`, `unstick` | none |

`mount` and `dismount` take `vehicle` = `farmPickup` for the pickup and `farmMotorcycle` for the finished motorcycle.

**Save.** `FarmData.CurrentVersion` 9 with `Debt`, `Story`, `FarmName`, `Bags`, `Pickup`, `HeldSinceUnixMs`, `LastPlayedUnixMs`, `WildStartUnixMs`, `Places`, `Parts`, `Dog`, `Stall`, `Records`; `ProfileData` with `Cash`, `FineOwed`, `Jobs` and `Medals`. `FarmData.Normalize` builds its result from `this`, so every field a migration sets must also be copied there, with a test. Old saves get no debt until the story starts.

**Hooks in existing code.**

- The server project lists shared files one by one. It gets a wildcard for the new shared folders.
- `FarmService.Tick` calls one `SampleSim.Step`. The move handler passes `drive[]` on.
- `GameRules.Apply` asks `SampleRules.Before` first, for known actions too (`refuel`, `repair`, `payFine`, `buyItem`, `plant`), and hands it unknown ones. City pumps, cash before account, and tagged beds live there.
- One `OnKnockedOut` is called from every place where a player goes down: the collapse in `GameRules.Apply`, `Strike`, and `FarmService.ApplyBites`.
- Bounds come from the server's settings, not from a constant. `WorldBounds.Half` stays 300 for the valley and for the game without the sample, so the existing movement, fuzz and client tests stay as they are.
- `Ground.At(x, z)` in Shared is the C# version of `ground` in `layout.py`, read from a 2 m grid built at load. The client asks it for the height of everything it places.
- The scenery generator moves to `Shared/Runtime/Sample/Scenery.cs`, as 02 explains.
- `FarmWorld` leaves a gap in the west fence, `Atmosphere` takes the sun's path from a setting, `FarmGame` asks an `ICameraRig`, `IDriver` and `IInputMap`, and `FarmBootstrap` builds `SampleClient`.

**Stand-ins, each working and simple.**

| Interface | Stand-in |
| --- | --- |
| `ISolidWorld` (shared) | Buildings as boxes, steep ground, no trees |
| `IVehicleSim` (server), `IDriver` (client) | Straight line, turns on the spot |
| `IPursuit` (server) | A test can set seen, lost, searched, arrested |
| `ITraffic` (server) | One car on the highway |
| `IPurse`, `IJobs`, `IDebt`, `IStory`, `IPlaces` (server) | Fixed values, accept every action |
| `ICameraRig`, `IInputMap` (client) | Camera and keys of today |
| `IHands` (client) | Two grey boxes that move with each action |
| `ICityView`, `IHud`, `ILook`, `ISounds`, `IPlacesView` (client) | Grey boxes, text lines, no change, silence |
| `Texts.Get(id, args)` (client) | Returns the id |

**Owns:** the files listed above for its turn, `Shared/Runtime/Sample/Layout.cs`, `LayoutData.g.cs` (generated from `sample-layout.json`), `SampleContracts.cs`, `Ground.cs` and `Scenery.cs`, `Server/Sample/SampleSim.cs`, `SampleRules.cs` and `StandIns/*`, `Client/Assets/Scripts/Sample/*`, `Tests/Sample/Contract*.cs`.

**Done when:** all existing tests pass with the sample off, and a named list of them with it on; a version 8 save loads and keeps everything; the snapshot budget test passes with 13 movers and four players; 100 seeds put no tree on a road; `Ground.At` matches every `groundSamples` value of the layout within 0.05 m, and loads in under 2 s on the test phone; the sample starts with stand-ins and shows grey boxes at the right places.

## Task 1. Driving and collisions

**Owns:** `Shared/Runtime/Drive/*` (`DriveModel.cs`, `DriveTuning.cs`), `Shared/Runtime/Solid/*` (`SolidWorld.cs`, `SolidGrid.cs`), `Server/Sample/VehicleSim.cs`, `Client/Assets/Scripts/Drive/*`, `Tests/Sample/Drive*.cs`, `Tests/Sample/Solid*.cs`, `Client/Assets/Tests/EditMode/Drive*.cs`.

- The server runs one input per tick at 20 Hz from a queue of at most 6. If the queue is empty it repeats the last input for 250 ms, then rolls out. More than 20 inputs a second are dropped, so sending faster does not mean driving faster.
- The client predicts with the same code, keeps unanswered inputs and replays them from `ackSeq`. Corrections below 0.5 m are smoothed over 150 ms.
- Other cars are drawn 150 ms in the past between two snapshots.
- Slope changes speed, steep ground is solid, and the quarry ramps use the short "air" state of 07, all in the same shared code.
- Walking uses `SolidWorld` as well. The pickup has one driver; a second player who tries gets a plain refusal.

**Done when:** a scripted driver finishes the farm to restaurant route, the district loop and the mountain in both directions on the server with no wall crossed at 100 random seeds; prediction and server differ by less than 0.5 m with 100 ms delay and 5% lost requests; one tick with four cars stays below 1 ms on the development PC.

## Task 2. City and road view

**Owns:** `Client/Assets/Scripts/World/City/*`, `Client/Assets/Resources/City/*`, `Client/Assets/Editor/City/*`, `Client/Assets/Tests/EditMode/City*.cs`.

Terrain in three grids, sea, beach, cliffs, streets, buildings, props, river, bridge, ford, far view, landmarks and distance steps, all from `Layout` and `Ground`. Plain boxes first, models after, with boxes as the fallback as `ModelLibrary` does now. Opens the farm fence at the gate.

**Done when:** every building and door in the layout is where the data says (test), the limits in 02 hold on the PC, and a picture from each of the 17 points and each of the 17 activities has been looked at, in first person height.

## Task 3. Camera and input

**Owns:** `Client/Assets/Scripts/CameraRig/*`, `Client/Assets/Scripts/Input/*`, `Client/Assets/Tests/EditMode/CameraRig*.cs`, `Client/Assets/Tests/EditMode/Input*.cs`.

The three cameras in 03 on foot and in the car, switching, mirror, look-back, the choice at the farm door, comfort settings, one input map for touch, keyboard and gamepad, last-device detection, movement relative to the camera, rebinding data.

**Done when:** in each of the three cameras the probe reports no spikes on foot, along a wall, through a door, on a slope and in the straight-line car of task 0; no picture is taken from inside a wall; the choice survives a restart; the mirror stays within 1.5 ms on the PC; and every action in 05 is reachable on all three devices (test over the map).

## Task 4. Traffic, police and chase

**Owns:** `Server/Sample/Traffic.cs`, `Server/Sample/Pursuit.cs`, `Server/Sample/Witness.cs`, `Shared/Runtime/Sample/StreetGraph.cs`, `Client/Assets/Scripts/City/MoversView.cs`, `Tests/Sample/Traffic*.cs`, `Tests/Sample/Pursuit*.cs`.

**Done when:** tests cover start, lost, search, hide, arrest, disconnect and the 180 s limit; no mover enters a building in one simulated hour; the bot from `balance.py`, moved into a C# test, gets away in 85 to 98% of first chases.

## Task 5. Money, jobs, debt and story

**Owns:** `Server/Sample/Purse.cs`, `Jobs.cs`, `Debt.cs`, `Story.cs`, `SampleClock.cs`, `EmptyFarm.cs` in the same folder, `Client/Assets/Scripts/Text/*` (Greek and English tables), `Tests/Sample/` files `Purse*`, `Jobs*`, `Debt*`, `Story*`.

Every change is saved before it is shown, and a repeated `commandId` never pays twice.

**Done when:** a scripted player finishes the sample by both ways, by arrest and extension, and by a missed instalment, with the test switch of `IPursuit` in place of the chase; each hold ends after 5 minutes; a killed server loses at most a minute of the calendar; money is conserved in a random-action test; an empty farm loses neither time nor money; every text id exists in both languages.

## Task 6. HUD

**Owns:** `Client/Assets/Scripts/Hud/*`, `Client/Assets/Resources/Hud/*`, `Client/Assets/Tests/EditMode/Hud*.cs`.

Everything in 05, driven by one `HudState` object so it can be built and photographed with invented data. It brings its own Greek and English labels for the controls; story texts come through `Texts.Get`. The old HUD stays for the game without the sample.

**Done when:** pictures of all states exist at 844 × 390, 1024 × 768, 1280 × 720 and 2560 × 1080 in both languages with nothing cut off or overlapping; a test measures button sizes in mm; contrast is at least 4.5 to 1.

## Task 7. Look and people

**Owns:** `Client/Assets/Scripts/Look/*`, `Client/Assets/Shaders/Sample/*`, `Client/Assets/Resources/People/*`, `Client/Assets/Resources/Cars/*`, `Client/Assets/Editor/People/*`, `Client/Assets/Tests/EditMode/Look*.cs`, `Art/provenance-people.json`. Tasks 2 and 8 write `Art/provenance-city.json` and `Art/provenance-sound.json`; task 9 joins them.

Direction 1 of 03, realistic, chosen by the owner on 2026-12-24. **First one corner:** street corner, farmhouse front, pickup with dashboard, one pair of hands, four lights, on PC and phone. Then a stop: the owner compares it with the target picture. After the yes: adult characters with walk, run, carry, harvest, sit and hands-up, first-person arms for each action listed in 03, dashboards, cars with turning wheels, the motorcycle and the dog. The owner approves each purchase or download first; until then capsules and boxes stand in, and stand-ins are never shown as the look of the game.

**Done when:** the corner has the owner's yes; farm, city, summit and beach are photographed at 09:00, 13:00, 18:30 and 22:00 in all three cameras; every action has its hands; no old chibi figure is in the frame; and every asset has its licence recorded.

## Task 8. Sound

**Owns:** `Client/Assets/Scripts/Sound/*`, `Client/Assets/Resources/Audio/Sample/*`, `Client/Assets/Tests/EditMode/Sound*.cs`.

Engine by speed, tyres, bumps, siren with distance, city bed, chase music that starts with the alarm and lets go with the search, a warm sound for the paid instalment.

**Done when:** no sound is needed to understand a state, and voices never exceed 16 on a phone.

## Task 10. Things to do

**Owns:** `Server/Sample/Places/*`, `Shared/Runtime/Sample/Places/*`, `Client/Assets/Scripts/Places/*`, `Tests/Sample/Places*.cs`, `Client/Assets/Tests/EditMode/Places*.cs`.

The four kits of 07 and the twelve places marked for the sample, the motorcycle parts, dog and stall. Built kit by kit in the order find, race, work, deal, so a late task still leaves whole kits. Places come from the layout file.

**Done when:** a scripted player finds all five parts and rides the motorcycle; a run cannot be won by skipping a checkpoint or by a false time from the client; medals and the wreck pay once, also with a repeated `commandId`; the stall sells nothing on an empty farm; a second test place can be added with one row of data.

## Task 9. Joining and proof (one thread, last)

**Owns:** everything during its turn. Merges in the order 1, 3, 2, 5, 4, 6, 10, 7, 8, running all tests after each merge.

**Done when:** a scripted player completes the sample against the real server and client, with real driving, police and money, by both ways and through an arrest; the camera probe passes in the real car; the whole existing test suite passes; a PC build and an Android build run; the first phone measurement is in `Docs/PERFORMANCE.md`; the Greek and English play-through lists for the five testers are written.

## Risks

| Risk | Early sign | Answer |
| --- | --- | --- |
| Driving feels late over the network | Task 1 test with 100 ms delay | Larger input buffer, softer correction; the socket carries input in step 4 |
| The far view is too heavy for phones | First Android build | Do it as soon as task 2 has boxes, not at the end; shorten the view to 160 m |
| Command journal cannot replay what the tick does (car position, clock release) | Journal replay test | Write the car's position with each accepted command, and the clock release as an entry of its own |
| The car is saved too often | Save count during a drive | Position is saved on getting out, on leaving and with money changes only |
| The game does not reach the target picture | The first corner beside the target | Stop there, choose fewer and better models or direction 2 before anything else is bought |
| No fitting pickup with a dashboard | Search in week one of task 7 | Have this one car modelled; it is the car the player sees most |
| First person makes people sick | Two testers in the first camera build | Level horizon, wider view, no head movement; the close camera stays one press away |
| Too many places | Task 10 falls behind | Ship whole kits, find first; the rest stays grey on the map |
| Existing prices differ between screens | Menu shows 900 for the compact car, the server takes 1400 (`FarmFocus.cs:461`, `GameWorld.cs:170`) | Base thread fixes it, prices come from the server |
