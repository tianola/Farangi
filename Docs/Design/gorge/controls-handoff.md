# Farangi controls handoff

The implementation worktree is `C:/DATA/Games/Farangi-Codex`, branch `codex/farangi-controls`, created at Farangi main `0245385`. The control design is `controls.md` on `farangi/claude/project-thread-y98yew` at `d3e46ed`. Local Claude tip `b5fdc7c` merges the same shared base and adds no controls implementation.

## Step 1

- `GorgeKeys` reads Farangi inputs. `GorgeClient` builds one movement input for the simulation tick and local render preview.
- In grip mode, mouse buttons, A/D, the gamepad triggers, and touch on the two halves of the screen open or close the corresponding hand. Each stick or finger can steer its own hand. Alt, the shoulder button or the touch glance button lets the player look while holding. The existing implicit right grip remains available until the player explicitly operates a hand.
- `GorgeGame.Preview` projects a copy of the local walk, climb or air body through the existing movement rules. Remote actors still interpolate. The preview does not step the farm or change the player's simulation state.
- The new regression exercises projection without advancing the farm. All 228 Gorge tests passed for the projection changes. A fresh compile of the worktree passed all 35 focused mechanics, boat and gait tests. The third Unity import included `GorgeKeys.cs` after regenerating its importer metadata.
- Unity Make and Windows build succeeded. EditMode passed 240/240. The keyboard/gamepad, simulated touch, and level/mechanism scenarios each reported zero failures. A second Windows build also passed the explicit A/D checks for left, right, both, release and exit. Physical phone input, analog pressure and measured network latency remain open.

## Parallel preparations

- `GorgeBoat` and `GorgeWater` have 11 physics tests. They cover independent oars, steering, braking, drag, mass, current and stability. The local files are ready for integration. Save state, seats, mooring, blade events and Unity are pending.
- `GorgeGait` derives alternating foot contact and push from actual displacement. Its ten focused tests passed, with 44 passing in the combined gait, land and air run. Game state, event transport, surface mapping and foot pose are pending.

The preparatory files remain local until their gameplay integration passes. The gamepad triggers use the existing binary grip protocol. Analog pressure, shared ride state and render prediction of mechanisms remain open. The plan's 120 ms / 3% network scenario and two-frame response still need measured validation.

## Next controls slice

Start with `boat1`, `boat2` and `boat4`. Add per-boat persisted state and initialize older saves from their current route position. Add manual boarding and disembarkation, two grips, and one physics step per boat per host tick. Preserve legacy `ride` for the bot until it can row. Verify mooring, restart and disconnect behavior before moving the physical position into the multiplayer snapshot. Keep `boat3` on its current route until its vertical dive is implemented.

For gait, measure the displacement actually accepted by `GorgeWalk.Feet`. Host movement should emit the foot event, while guest replay and render projection advance only their copy of the gait state. Add a serializable phase to `Body` and copy it in `Body.Set`. Preserve the phase when an input packet is late. Use the material IDs in the sound branch's `Art/Sound/README.md`. Disable the old render-counted footstep when the new event drives sound, to avoid playing it twice.

## Rebuild in a fresh worktree

The generated Rim textures are ignored by Git. Before `Make`, copy `Client/Assets/Rim/Textures` from the last working Farangi base worktree or regenerate them with the commands in `Art/Rim/README.md`. The main checkout's `Artifacts/rim-source/Textures` has the surface maps and `means.json`, but lacks the seven generated person textures. Pass the original local Rim `Made` and Gorge `Kit` directories to `gorge.ps1`. Build output stays in the worktree's `Artifacts/Farangi`. Check the Unity turn before each invocation.
