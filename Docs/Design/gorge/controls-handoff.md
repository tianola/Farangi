# Farangi controls handoff

The implementation worktree is `C:/DATA/Games/Farangi-Codex`, branch `codex/farangi-controls`, created at Farangi main `0245385`. The control design is `controls.md` on `farangi/claude/project-thread-y98yew` at `d3e46ed`. Local Claude tip `b5fdc7c` merges the same shared base and adds no controls implementation.

## Step 1

- `GorgeKeys` reads Farangi inputs. `GorgeClient` builds one movement input for the simulation tick and local render preview.
- In grip mode, mouse buttons, A/D, the gamepad triggers, and touch on the two halves of the screen open or close the corresponding hand. Each stick or finger can steer its own hand. Alt, the shoulder button or the touch glance button lets the player look while holding. The existing implicit right grip remains available until the player explicitly operates a hand.
- `GorgeGame.Preview` projects a copy of the local walk, climb or air body through the existing movement rules. Remote actors still interpolate. The preview does not step the farm or change the player's simulation state.
- The new regression exercises projection without advancing the farm. All 228 Gorge tests passed for the projection changes. A fresh compile of the worktree passed all 35 focused mechanics, boat and gait tests. The third Unity import included `GorgeKeys.cs` after regenerating its importer metadata.
- Unity Make and Windows build succeeded. EditMode passed 240/240. The keyboard/gamepad, simulated touch, and level/mechanism scenarios each reported zero failures. A second Windows build also passed the explicit A/D checks for left, right, both, release and exit. Physical phone input, analog pressure and measured network latency remain open.

## Step 2 and 3: the boats (branch `claude/project-thread-y98yew`)

`boat1`, `boat2` and `boat4` have no automatic crossing any more. `boat3` keeps its scripted `ride` until the dive (step 6 of the plan).

- **State.** `RideState` in `State.rides`: `dock` (-1 on the water), `left` (jetty just untied from, until 4.5 m away), `came` (just arrived, so the offer is to step ashore), blades in the water, hull. Save version 2, network version 8. `MendRides` upgrades a version 1 farm: a tied boat stays, a boat that was crossing drifts where it was and its passenger stands on the nearest jetty.
- **Verbs.** `board`, `castOff`, `grip` an oar, `moor` (throws the line within 3.2 m), `bail`, `leave`. `moor` and `bail` also work with an oar in the hands. Space leaves the boat within 1 m of the mooring point.
- **Hands.** `Grip.Oar`: a closed hand puts the blade in, an open one lifts it. `oarR` alone works both oars; a second player may take `oarL`. `Grip.Line`: a rope only pulls. `boatN.line` is on board, `boatN.rope0/1` stand at the jetties and haul the boat from anywhere, round the jetties (`GorgeRides.Course`). A pull from the far side unties an empty boat.
- **Noise.** One `oarIn` and one `oarOut` per closing, each with `GorgeEvent.loud`. A hand that already sweeps back when it closes is quiet. Above `GorgeRides.Quiet` it goes to `Sounds`, so foes hear it. `hull` is a bump.
- **Breath.** A hurried stroke costs, a calm one pays for itself, open hands rest.
- **Automatic player.** `GorgeBot.Cross` uses the same verbs and hands.
- **Network.** The rower predicts the boat. Corrections fade through `RideState.Shown()` and `Looks()`; draw from these, never from `boat.at`.
- **Screen.** `GorgeHullView` draws hull, oars, lines, posts and fog and gives the hands their places. `GorgeHullForms` builds the models, so a change there needs `Make`. The camera looks at the bow and the two hands are swapped there (`GorgeClient.Facing`), because the rower faces the stern. Through the eyes nothing is swapped.
- **Shared files touched:** GorgeGame, GorgeActs, GorgeState, GorgeGrip, GorgeGuest, GorgeWire, GorgeText, GorgeLook, GorgeReach, GorgeBot, SeaLevel, GorgeBuild, GorgePlayer.

Checked: `Tests/Rides` (32 tests, with two rowers at 200 ms each way), whole days of the diver, and a copy of a real version 1 farm loaded, played, saved again and crossed with all three boats. The client and editor code compile outside Unity. In-game check: `Art/Gorge/play.ps1 -Mode -gorgeRow`, see the last section for its result.

## Owed to the fights

Their rules are on `farangi/main` (e6db6e0), see `combat-handoff.md`. Written in 08f00cd. In-game check: `play.ps1 -Mode -gorgeTug`, see the last section.

- `GorgeHand.Held(body)` says what both hands work with: a mechanism, or the thread of a foe (`Mode.Led`, `on = "foes/<id>"`). `GorgeKeys`, `GorgeTouch` and `GorgeClient` read two hands whenever it is not null. `GorgeInput.at` is the clock at which the stroke began.
- `snatch`, `pull` and `reclaim` from `game.FightOffer(key)` go before the shared offer on the use button.
- `Whistle` asks `Masked(p)` first.
- Holding shift does not pull by itself here, as it does on a mechanism.
- On the screen: `GorgeTugView` draws the line from the chest of the foe to the hands, `GorgeActor.Tugging` leans the body back against it. The foe itself does not react yet. Its body belongs to the characters and the fights (`GorgeRigs.Foes`).
- Tell the coordinator when the hands are on main: step 5 of the fights waits for them.

## Feet (step 7), begun

- **Rules.** Walking has momentum in `body.vx, vz`: 9 m/s² to gather speed, 12 to stop, up to 26 to turn back (`GorgeWalk.Push, Brake, Plant`). It never carries a body over an edge. A soft landing keeps speed only when the player steers that way, or a blow would push people out of the level. `Tests/Rides/GorgeWeightTests.cs`.
- **Screen.** `GorgeStride` runs `GorgeGait` over the movement that is drawn, for every figure, so a contact is seen and heard on the same frame. Planted feet stay, the other one swings to where the body will be. `RimCourier.Beat` takes its phase from there.
- **Different from the plan:** there is no phase in `Body`. The screen and the host each run `GorgeGait` over the movement they see.
- **What the host counts.** `GorgeTreads`: the event `GorgeGame.Trod` for every step, `TraceOf(key)` for the last 4096 of them (sea, stage, the double of the fights), and `level.Noise` above `SoftStep`. A run reaches a foe's ears at about 10 m, a walk with an empty basket does not, a full basket can be heard.
- **Leaps and landings.** `Body.again` remembers a leap asked for up to .12 s before the floor. Up to `GorgeAir.Hard` a landing runs on. Above it: a roll that keeps the speed for half the breath when one steers onwards, otherwise a hand on the ground and .25 s still. The event `land` carries `roll` or `hand`. The leap from a stand keeps its full length, because with less nobody leaves the nail of the lamplighter.
- **Forgiveness at an edge** needs nothing: feet never leave a floor without a leap.
- **Check.** `play.ps1 -Mode -gorgeStride -Pictures <folder>` writes side-view sheets every 33 ms and measures sliding and flight.
- **Sound.** `GorgeLook.Trod` tells of every foot on the frame where it is seen. `GorgeAudio` plays land and push by what the floor is called (`Material`), a landing as `drop`, and the oars, bucket and line from `Hands/`. `Sound.Step` is not called any more.
- **Stopping, slopes, stairs** (234aaf2). Whoever stops or turns back from a run drags the feet once (`Body.skids`, `GorgeFootKind.Skid`). The body leans into a slope. The eyes follow a stair smoothly.
- **Downhill** (`GorgeWalk.Downhill`, only on `Land`). From `Slopes` (.36 m down for a metre) a run gathers speed and needs room to stop, a walk stays a walk. From `Loose` (.7) the feet slide: one steers with the weight, leans back against the hill to brake, and standing still or climbing holds. `Fastest` is 6 m/s. In front of ground steeper than `Land.Steep` feet still stop, because the land tests of the base promise that. `Tests/Rides/GorgeDescentTests.cs`. No level has such ground yet, so it has not been seen in the game.
- **Left:** wet ground, which no level sets yet. A switch in the settings for the sway of the camera (`PlayerPrefs gorge.sway`, step 11).

Then the plan's order: 8, 4, 5, 9, 6, 10, 11.

## Cable cars, water lifts, moon and hoist (step 5): on this branch, one check short of main

On this branch since 1eb895a, merged with the hanging town in 071b58e. **Paused 27 December, about 07:30. The user paused everything: go on only when the user says so.** The tests on the merged code (de447eb) were stopped half way, so run them all first. Then: Unity and the usage limit go first to the new build and the sample of the new style. When Unity is free again: `Windows`, `-gorgeCabin`, `-gorgeHaul` (flaps of the stage lift), `friends.ps1` (the line `Farthest`), look at the pictures, then main. No new `Make` is needed unless main brings a change of the map.

- **Rules** (`GorgeCabin`): `p.Drum(car, fast, heavy)` gives a cable car a brake, a crank with two gears and a winch at each stop. A spring shuts the brake, a hand lifts it. The counterweight weighs the cabin and half a person. The crank and the winch take hold of the cable only while a hand pulls (`Joint.Pulled`). Arriving faster than 1 m/s throws people, faster than 2,5 m/s also tips the basket.
- `car1`: 13 s down and 14 s up with a calm hand, 9 s down when nobody brakes. Any company of one to four reaches both stops of `car1` and `car2`.
- **Keys:** W and S up and down, shift lets it run, F or LB changes the gear. Verb `gear`, flag `<car>.low`. **Network version 12.** `Make` is needed.
- **Water** (`GorgeTank`, `car3` and `car4`): `p.Water(car, above, yaw, below, yaw)`. One spring at the top fills whichever tank is up there, from a lever at either stop, and the tank below empties itself. The weight of the water does the work and the player holds the brake. One calm person pours for 1,7 s and travels about 40 s. Overfilled it runs at 3,5 m/s and may throw people. Without water it can still be cranked, for minutes.
- **Different from the plan:** no cock to empty one's own tank on the way. It could only stop the lift, and the crank already covers that.
- **Screen and sound:** `GorgeTankView` (tubs, level, stream, a float at each lever), `GorgeWeightForms` for the models, `GorgeMachineSound` for cable, crank, brake and water, with pitch and loudness from the real speed.
- **The moon** has the same crank, heavier (`p.Drum("moon", .55f, 2.9f)`): 12 s down and 23 s up with a calm hand. It stays locked until its lever is pulled.
- **The lift of the hall `car5`** has the crank too (`p.Drum("car5", .45f, 2.6f)`): 24 s down, 59 s up alone. Four people with full baskets need nine minutes up. `boat3` alone still moves by itself, until the dive.
- **The hoist of the farm** (`GorgeHoist`): the rope beside it (`<hoist>.rope`) lifts the weight, then `send` lets the basket go. The higher the weight, the faster it travels: 3 s of pulling give 68 s, 8 s give 32 s. Below .3 it refuses (`no.hoistWeight`).
- **Models stay plain** (coordinator, 27 December): a new style is coming. All of them are in `GorgeWeightForms` and `GorgePlain.Handle`.
- **The latch** (`GorgeCabin.Latch`, `Latched`): with the brake shut, a cabin within 15 cm of a stop slides home. Without it a full basket stalled the crank 2 cm short, letting go sank the cabin 10 cm, and nobody could step out. `A_diver_reaches_the_bottom_and_wakes_at_home` found it. The automatic player also rests by the breath it can still get (`GorgeBot.Rests`).
- The stage lift went through closed boards at its upper stop. `GorgeWeightView.Gap` leaves a hole in the grating and two flaps open when the lift passes. For the rules the floor stays whole.
- `GorgeGuest.Farthest` names the largest correction in the log of `friends.ps1`, to find the one of about a metre.
- In-game check `-gorgeCabin`: `Make`, `Windows`, then `play.ps1 -Mode -gorgeCabin -Limit 900`.
- **Build of 5c289a1, 27 December, 03:00:** 1139 of 1139 tests. `-gorgeCabin` 2 wrong, 59 pictures looked at, 102 fps in the middle. Cable cars, water lifts, moon and hall lift have no fault. Both wrong ones are the hoist: W held the hand still on a rope, only Shift pulled. Fixed after it in `GorgeClient` (W pulls every rope that is a mechanism), **not seen in the game yet**.
- The hint about the strong gear came up on the water lifts although the water did the work. Fixed at the same time (`GorgeClient.Uphill`), not seen either.
- **Still to look at:** no picture of the check shows the stream of water from near. At the upper stops of `car1` and `car3` a post of the station goes through the roof of the cabin.

## Rebuild in a fresh worktree

The generated Rim textures are ignored by Git. Before `Make`, copy `Client/Assets/Rim/Textures` from the last working Farangi base worktree or regenerate them with the commands in `Art/Rim/README.md`. The main checkout's `Artifacts/rim-source/Textures` has the surface maps and `means.json`, but lacks the seven generated person textures. Pass the original local Rim `Made` and Gorge `Kit` directories to `gorge.ps1`. Build output stays in the worktree's `Artifacts/Farangi`. Check the Unity turn before each invocation.

## In-game result

- 2026-12-26 13:42, code of 0f65f6b: `-gorgeRow` had 0 wrong and 14 pictures, 105 fps in the middle. The pictures were looked at. Long hints covered what was being said, fixed in 21c53c3.
- 13:46: `-gorgeStride` had 5 wrong, all about planted feet that move. The measurement was unfair: the first picture of the side camera takes half a second, and a foot could lift and land again within that frame. Two real faults were behind it as well: the first step from a stand moved a foot that already stood, and after a jump in place the feet were left behind. The roll went up to the height of the head. All fixed in 21c53c3.
- The crash "level0 is corrupted" of 12:46 came from the copied `Client/Library`. Deleting `Bee`, `PlayerDataCache`, `BuildPlayerData` and `ScriptAssemblies` in this worktree's own `Client/Library`, then `Make` and `Windows`, cured it.
- 16:18, code of 21c53c3: `-gorgeStride` 0 wrong, every planted foot moves 0,0 cm, sheets looked at. `-gorgeTug` 0 wrong, 9 pictures looked at: hints and lines no longer cover each other, but the body stood still while it pulled. Fixed after 234aaf2, not seen in the game yet.
- 16:43, code of 234aaf2: `-gorgeRow` 0 wrong, 14 pictures looked at, 104 fps in the middle, no hint covers a line. `-gorgeStride` 2 wrong: a planted foot moved 9,7 cm when the first step after a skid began. Fixed in b1f7349.
- 17:05, code of 14e5b22 (merged with main 421643c): 379 of 379 Gorge, Rides, Cast and sound tests pass, `Windows` succeeded. `-gorgeStride` 0 wrong and `-gorgeTug` 0 wrong with the body of the Gatherer, sheets and pictures looked at: skids, both stairs, the lean and the line of the pull.
- 66f2619 merges main 04f9c69, which brought sounds only, no game code. The suite runs once more on it, then it goes to main. The boat's sounds in `Hands/` are the sound thread's to wire, see `sound-handoff.md`.
- 17:43, code of d6c4a7e: 393 of 393 tests, `Windows` succeeded, `-gorgeLedge` 0 wrong, 22 pictures looked at: three leaps end in both hands and are pulled up in .7 s, the hands move .88 m along the gallery and let go, a run goes over the bench and the barrel. At the bench the camera of the check stood against the house, so its pictures show only the hood. The barrel shows the pose.

- 2026-12-26 evening, code of f36e30d: 991 of 991 tests, `Make` and `Windows` succeeded, `-gorgeCrag` 0 wrong, 21 pictures looked at, 114 fps in the middle. One fault in the pictures: a dark square on the wall beside the lantern. I take it for the near plane of the flame's shadow (`RimLife`, .16 m). `GorgeActor` now sets .075 and hangs the lantern behind a climber. The next pictures have to show whether that was it.

## Edges and low things (step 8, first half)

On main with d6c4a7e.

- `GorgeLedge` (`Mode.Hang`): a leap that falls short catches an edge up to 1.1 m above the floor it left. Forward pulls up, sideways moves along, back lets go. The verb `lower` hangs from an edge from above, where there is something below to land on.
- `GorgeVault` (`Mode.Over`): a run faster than `Fast` goes over a block up to 1.15 m high with a hand on top and keeps its speed.
- Ducking under a beam and a narrow crack have nothing in the map to try them on.

## Rock (step 8, second half)

- **A level writes** `p.Rock(id, foot, yaw, wide, tall, seed)` or gives its own `Hold[]`. The edge of the floor above must lie right over the foot. Everything that is seen (`GorgeCragView`) is built out of the rules while playing, with the shapes of `GorgeCragForms`, so only a change to those needs `Make`. No level has a rock yet: the levels decide where they stand.
- **Holds:** firm, edge (rests both hands), crack, loose (crumbles after 1.5 s of weight), wet (slips after 2.6 s, the free hand rubs it dry). `Body.gr, gl` are the holds of the two hands from 1, 0 is open. Both open for half a second is a fall.
- **Hands:** a direction is enough and the hands find their way. While a mouse button or a trigger holds one hand, the mouse or the stick leads the other (`GorgeInput.own`). A touched hold goes in `GorgeInput.hold`. Space throws the body to what the arm does not reach.
- **On top** the verb `tie` leaves a rope for everybody, kept in the save as the flag `gate.tied.<id>`. Beside the rope the bare rock can still be climbed.
- **Network version 10** (9 is taken by `claude/project-thread-djv5fd`), because `Body` and `GorgeInput` have new fields. The save stays at 2.
- In-game check: `Make`, `Windows`, then `play.ps1 -Mode -gorgeCrag`, which puts two rocks beside the rope of the nook for itself. Result in the section above.

## The guest was pulled back (57411c7)

The host stepped a body with an empty input whenever the guest's step came late, so the guest was corrected. Now the host waits up to 6 ticks for it (`Awaits`). On an uneven line this went from dozens of corrections to 3 in a day of play, in the tests. In the game (`friends.ps1`, code of f36e30d, 0 wrong on both sides, pictures looked at) the guest went from 24 corrections to 10, and the other side had 6 of at most 0,08 m. One of the 10 was 1,08 m. The log does not say when it happened. The check cuts the line on purpose, which is one suspect, but nobody has shown it.

## Rope, wall ladder and rope lift (step 4)

Written in e4e52c3.

- **Rope and ladder** (`GorgeHaul`): one hand holds, the other reaches. Forward climbs by itself, a held button or trigger lets the mouse or stick lead the hand. Run and down slides, which costs breath on a rope. A rope swings (`Body` carries the swing) and space leaps off it. A ladder is left only away from the wall.
- **Holding the rope for a friend** (`GorgeGame.Holder`, `Eased`): the verb `holdRope` alone keeps it slack. While a button is held (`GorgeInput.own`, `Body.gr == 1`) it is taut: the climber pays less breath and a fall stops at once, and the friend pays instead.
- **The stage lift `lift1`** hangs on the rope `lift1.rope` with a sandbag as its weight. Empty, it rests above. S lets the rope run, pulling brings it up. The verbs `unbag` and `bag` take the bag off and put it back (flag `lift1.bare`). Without the bag and without hands it falls and throws whoever stands in it (event `thrown`).
- **`Cranked`** frees a rider only on arrival. Before, a rider was put out on the first tick of the way.
- **Screen:** `GorgeRopeView`, `GorgeWeightView`, and `GorgeWeightForms` for the models, which needs `Make`. The map also emits each rope as the part `climb/<id>`.
- **Network version 11.** The save stays at 2.
- Tests: `GorgeHaulTests`, `GorgeLiftTests`. In-game check: `play.ps1 -Mode -gorgeHaul`.
- 1018 of 1018 tests on e76124c, merged with main 6f802d3.
- **Build of e76124c, 26 December, about 22:25:** `-gorgeCrag` 0 wrong, `friends.ps1` 0 wrong on both sides (3 and 6 corrections, one of 0,94 m, cause unknown), `-gorgeHaul` 2 wrong. Both wrong ones came from the check itself: the figure still hung on the rope when it was sent to the top. All pictures looked at.
- **After the fights came in** (34f572a, 26 December, about 23:30): 1061 of 1061 tests, `-gorgeHaul` and `-gorgeCrag` 0 wrong, `friends.ps1` 0 wrong on both sides with 2 and 2 corrections, one of 0,99 m while walking, cause unknown. All pictures looked at. The hoe rests while a friend's rope is held.
- **Lantern on rock:** a larger bias hid the triangles but took the light away, so a climber's lantern now has a weaker shadow (43bb36d). Faint edges are left.
- **Camera on rock** (ccd52c3, ccb900e): with rock behind the back the camera went into the climber. It now goes round to where there is room (`GorgeClient.Round`). `-gorgeCrag` says WRONG when the eyes stay nearer than 1,2 m for more than a second.
- **On main since 27 December, about 02:20** (code of cc7c93a): `-gorgeCrag` 0 wrong, 21 pictures looked at, 125 fps in the middle. 1084 of 1085 tests, and the last one (`ContractSampleTests`, a stopwatch) passes when it runs alone. Close below the top edge the camera still comes near for half a second.
- Letters that go missing from the day and the clock are not a fault: the depth takes names (`GorgeClient.Kept`).
- **Left of step 8:** ducking and narrow cracks, moving things to climb on, a hand from above.
