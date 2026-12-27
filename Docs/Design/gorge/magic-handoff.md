# Magic and living world: handoff

Folder: this worktree of `gorge/magic`. Push only to the private remote `farangi` (tianola/Farangi), never to `origin` (public). No pull requests.
Plan: `magic.md` in this folder. Ownership and version table: `../09-GORGE-PLAN.md` section 8.

## Done
- 2026-12-26: `farangi/main` (9e19fcb) merged into the branch.
- Step 1: `Shared/Runtime/Gorge/Magic/` holds `GorgeWind` (one wind from position, clock seconds and the day's seed; travelling gusts; the gorge breathes; calmer deep down; soft zones), `GorgeRipples` (`GorgeRipple` balls that spread; 48 slots, 16 on a phone) and `GorgeMagic` (host `GorgeEvent` to ripple; a whistle's `echo` is born when the whistle reaches it). Tests in `Tests/Gorge/Magic/`.
- Checked: `dotnet test --filter FullyQualifiedName~Gorge`, 298 passed, 0 failed. Unity not opened yet.

## Decisions
- "Ripple", not "pulse": `Foes/GorgePulse` is already the fight beat.
- Nothing new is saved or sent: ripples are rebuilt on each client from events, so no save or wire version is taken.
- A windy day is 2.1 times stronger, the number `GorgeLook` uses today.
- The wind uses only sines so the HLSL copy can match it.

- Step 2, first part: `Client/Assets/Gorge/Magic/` holds `GorgeMagicView` (joins `GorgeLook` as one more view, feeds the shader globals) and `Shaders/GorgeWind.hlsl` + `RimField.hlsl`. Checked: C# client compiles outside Unity (globbed copy of the csproj), `RimField.hlsl` compiles with fxc vs_5_0, constants compared by test. Not seen on screen yet.

## Joined to the shared shader (2026-12-26, asked by the coordinator)
`Rim.hlsl` includes `RimField.hlsl`; with the field closed the leaves render pixel for pixel as before (`Editor/Magic/GorgeMagicCheck`, method `Run`, argument `-magicShots <folder>`). Shader and rules wind differ by at most 0.00023 on the GPU. The check uses the project's own render settings, not the game's pipeline.

## In main (2026-12-26)
Wind, ripples, plants and motes entered `farangi/main` with 6f802d3 (full game build and `-gorgeLevels`, 0 wrong).

## Threads and the echo, first part (2026-12-26)
- `Shared/Runtime/Gorge/Magic/GorgeThreads.cs`: a thread for each find, hidden thing and name still on its nail; five beats of an echo's answer. Read from the state, nothing saved or sent.
- `Magic/Resources/GorgeThreads.shader` + `Shaders/GorgeThreads.hlsl`: drawn by `GorgeMagicView`; a second pass shows the answering one through walls.
- Seen in the game (`-gorgeHands`, 0 wrong): the thread above the tailor's nail.
- Not seen yet: the through-wall glow, the motion (needs video), a phone.

- The townspeople bend the plants (`GorgeCrowd.Here` joins the touchers). Threads are in `farangi/main` with b234a55.

- Echo on video: run the built game with `-magicFilm <folder>` (`Magic/GorgeMagicFilm`), then ffmpeg concat on its `frames.txt`. Set vsync off, or a dark screen gives 4 fps. Echo thread and motes strengthened; it still reads modest beside the old glint of `GorgeLook`.

## Paused 2026-12-27 (coordinator)

The user does not like how the game looks now. The thread that rebuilds characters and graphics is making a sample of a new style. Do not continue until the coordinator says the style is ready; the glow and the thread must match it.

Next step when resumed: at least three different kinds of things answer the whistle at staggered times, each with its material's response, and a trace stays behind.

## Next
1. The user judges the echo on video ("does it breathe"), magic.md step 4: the hand movement that gives the pitch, three kinds of things answering at staggered times, the trace left behind.
2. Close the threads from the menu (magic.md asks for it; the menu is not this piece's file).
3. Every new file and folder under `Shared/` or `Client/Assets/` needs its `.meta`.
