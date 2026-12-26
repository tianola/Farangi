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

## Waiting on the look piece (owner of `Rim/Shaders/Rim.hlsl`)
Nothing moves until this is in. After `#include "Lattice.hlsl"` add `#include "../../Gorge/Magic/Shaders/RimField.hlsl"`. In `RimSway`, put the three wind lines (from `float t = ...` to the last `w.xz += ... * .10;`) in the `else` of `if (RimFieldOn()) w = RimFieldSway(w, sway, seed);`. The courier push stays below for both.

## Next
1. After the include: one Unity check through `Tools/Unity-Turn.ps1` (pictures with the field on and off, a compute comparison of HLSL and C# wind), then `git push farangi HEAD:main` once checks pass (the owner approved this).
2. Done, unseen: motes (`Shaders/GorgeMotes.hlsl`, `Resources/GorgeMotes.shader`), dust that a ripple lights and throws; 160 per ripple, 100 on a phone. Threads (hanging things) are still to do.
3. The first whole magic with five beats: echo.
4. Every new file and folder under `Shared/` or `Client/Assets/` needs its `.meta`.
