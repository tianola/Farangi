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

## Next
1. Before main (plan section 8 rule 9): merge `farangi/main`, all gorge tests, `gorge.ps1 -Method Make`, `-Method Windows`, `play.ps1 -Mode -gorgeLevels`, then `git push farangi HEAD:main`.
2. Threads (hanging things), then the first whole magic with five beats: echo.
3. Every new file and folder under `Shared/` or `Client/Assets/` needs its `.meta`.
