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
              └── 8 Sound ────────────────────┘
```

Tasks 1 to 8 do not wait for each other: each works against the stand-ins of task 0. Checks that need two real parts are in task 9. With fewer threads, the order of value is 1, 2, 3, 5, 6, 4, 7, 8.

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
| Move request | `drive[]`, up to 6 of `{int seq; float throttle, steer, brake; bool hand}` |
| Vehicle | `yaw`, `velocity`, `ackSeq`, `crates`, `farmOwned`, `driverId` |
| `FarmSnapshot` | `farmName`, `movers[]` `{id, kind, x, z, yaw, speed, mode}`, `bags[]` `{id, x, z, coins, goneAtUnixMs}`, `debt`, `story`, `offers[]` `{id, kind, pay, seconds, untilHour}` |
| Player | `cash`, `fineOwed`, `canUnstick`, `chase {mode, seen, searchLeft, arrest}`, `jobs[]` `{id, kind, parcels[]}` with parcels `{id, x, z, pay, secondsLeft, hits, done}`, `messages[]` `{id, textId, read}` (last 5) |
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
| `openLetter`, `takeBox`, `askExtension`, `unstick` | none |

`mount` and `dismount` take `vehicle` = `farmPickup` for the pickup.

**Save.** `FarmData.CurrentVersion` 9 with `Debt`, `Story`, `FarmName`, `Bags`, `Pickup`, `HeldSinceUnixMs`, `LastPlayedUnixMs`, `WildStartUnixMs`; `ProfileData` with `Cash`, `FineOwed` and `Jobs`. `FarmData.Normalize` builds its result from `this`, so every field a migration sets must also be copied there, with a test. Old saves get no debt until the story starts.

**Hooks in existing code.**

- The server project lists shared files one by one. It gets a wildcard for the new shared folders.
- `FarmService.Tick` calls one `SampleSim.Step`. The move handler passes `drive[]` on.
- `GameRules.Apply` asks `SampleRules.Before` first, for known actions too (`refuel`, `repair`, `payFine`, `buyItem`, `plant`), and hands it unknown ones. City pumps, cash before account, and tagged beds live there.
- One `OnKnockedOut` is called from every place where a player goes down: the collapse in `GameRules.Apply`, `Strike`, and `FarmService.ApplyBites`.
- Bounds come from the server's settings, not from a constant. `WorldBounds.Half` stays 300 for the valley and for the game without the sample, so the existing movement, fuzz and client tests stay as they are.
- The scenery generator moves to `Shared/Runtime/Sample/Scenery.cs`, as 02 explains.
- `FarmWorld` leaves a gap in the west fence, `Atmosphere` takes the sun's path from a setting, `FarmGame` asks an `ICameraRig`, `IDriver` and `IInputMap`, and `FarmBootstrap` builds `SampleClient`.

**Stand-ins, each working and simple.**

| Interface | Stand-in |
| --- | --- |
| `ISolidWorld` (shared) | Buildings as boxes, no trees |
| `IVehicleSim` (server), `IDriver` (client) | Straight line, turns on the spot |
| `IPursuit` (server) | A test can set seen, lost, searched, arrested |
| `ITraffic` (server) | One car on the highway |
| `IPurse`, `IJobs`, `IDebt`, `IStory` (server) | Fixed values, accept every action |
| `ICameraRig`, `IInputMap` (client) | Camera and keys of today |
| `ICityView`, `IHud`, `ILook`, `ISounds` (client) | Grey boxes, text lines, no change, silence |
| `Texts.Get(id, args)` (client) | Returns the id |

**Owns:** the files listed above for its turn, `Shared/Runtime/Sample/Layout.cs`, `LayoutData.g.cs` (generated from `sample-layout.json`), `SampleContracts.cs` and `Scenery.cs`, `Server/Sample/SampleSim.cs`, `SampleRules.cs` and `StandIns/*`, `Client/Assets/Scripts/Sample/*`, `Tests/Sample/Contract*.cs`.

**Done when:** all existing tests pass with the sample off, and a named list of them with it on; a version 8 save loads and keeps everything; the snapshot budget test passes with 13 movers and four players; 100 seeds put no tree on a road; the sample starts with stand-ins and shows grey boxes at the right places.

## Task 1. Driving and collisions

**Owns:** `Shared/Runtime/Drive/*` (`DriveModel.cs`, `DriveTuning.cs`), `Shared/Runtime/Solid/*` (`SolidWorld.cs`, `SolidGrid.cs`), `Server/Sample/VehicleSim.cs`, `Client/Assets/Scripts/Drive/*`, `Tests/Sample/Drive*.cs`, `Tests/Sample/Solid*.cs`, `Client/Assets/Tests/EditMode/Drive*.cs`.

- The server runs one input per tick at 20 Hz from a queue of at most 6. If the queue is empty it repeats the last input for 250 ms, then rolls out. More than 20 inputs a second are dropped, so sending faster does not mean driving faster.
- The client predicts with the same code, keeps unanswered inputs and replays them from `ackSeq`. Corrections below 0.5 m are smoothed over 150 ms.
- Other cars are drawn 150 ms in the past between two snapshots.
- Walking uses `SolidWorld` as well. The pickup has one driver; a second player who tries gets a plain refusal.

**Done when:** a scripted driver finishes the farm to restaurant route and the district loop on the server with no wall crossed at 100 random seeds; prediction and server differ by less than 0.5 m with 100 ms delay and 5% lost requests; one tick with four cars stays below 1 ms on the development PC.

## Task 2. City and road view

**Owns:** `Client/Assets/Scripts/World/City/*`, `Client/Assets/Resources/City/*`, `Client/Assets/Editor/City/*`, `Client/Assets/Tests/EditMode/City*.cs`.

Streets, buildings, props, river, bridge, ford, far view and distance steps, all from `Layout`. Plain boxes first, models after, with boxes as the fallback as `ModelLibrary` does now. Opens the farm fence at the gate.

**Done when:** every building and door in the layout is where the data says (test), the limits in 02 hold on the PC, and a picture from each of the 17 points has been looked at.

## Task 3. Camera and input

**Owns:** `Client/Assets/Scripts/CameraRig/*`, `Client/Assets/Scripts/Input/*`, `Client/Assets/Tests/EditMode/CameraRig*.cs`, `Client/Assets/Tests/EditMode/Input*.cs`.

The camera in 03, one input map for touch, keyboard and gamepad, last-device detection, movement relative to the camera, rebinding data.

**Done when:** the camera probe reports no spikes on foot, along a wall and in the straight-line car of task 0, and every action in 05 is reachable on all three devices (test over the map).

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

Looks A and B behind one setting that changes at once, evening light with the sun going down in the west, adult characters with walk, run, carry, harvest, sit and hands-up, cars with turning wheels. The owner must approve the downloads first; until then capsules and boxes stand in.

**Done when:** both looks are photographed at 09:00, 18:30 and 22:00 at the farm and in the city, no old chibi figure is in the frame, and every asset has its licence recorded.

## Task 8. Sound

**Owns:** `Client/Assets/Scripts/Sound/*`, `Client/Assets/Resources/Audio/Sample/*`, `Client/Assets/Tests/EditMode/Sound*.cs`.

Engine by speed, tyres, bumps, siren with distance, city bed, chase music that starts with the alarm and lets go with the search, a warm sound for the paid instalment.

**Done when:** no sound is needed to understand a state, and voices never exceed 16 on a phone.

## Task 9. Joining and proof (one thread, last)

**Owns:** everything during its turn. Merges in the order 1, 3, 2, 5, 4, 6, 7, 8, running all tests after each merge.

**Done when:** a scripted player completes the sample against the real server and client, with real driving, police and money, by both ways and through an arrest; the camera probe passes in the real car; the whole existing test suite passes; a PC build and an Android build run; the first phone measurement is in `Docs/PERFORMANCE.md`; the Greek and English play-through lists for the five testers are written.

## Risks

| Risk | Early sign | Answer |
| --- | --- | --- |
| Driving feels late over the network | Task 1 test with 100 ms delay | Larger input buffer, softer correction; the socket carries input in step 4 |
| The far view is too heavy for phones | First Android build | Do it as soon as task 2 has boxes, not at the end; shorten the view to 160 m |
| Command journal cannot replay what the tick does (car position, clock release) | Journal replay test | Write the car's position with each accepted command, and the clock release as an entry of its own |
| The car is saved too often | Save count during a drive | Position is saved on getting out, on leaving and with money changes only |
| Two looks double the work | Task 7 falls behind | Finish A, leave B at flat colours and outline |
| Existing prices differ between screens | Menu shows 900 for the compact car, the server takes 1400 (`FarmFocus.cs:461`, `GameWorld.cs:170`) | Base thread fixes it, prices come from the server |
