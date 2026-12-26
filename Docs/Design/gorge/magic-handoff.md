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

## Next
1. `Client/Assets/Gorge/Magic/Shaders/GorgeWind.hlsl` (same maths, no URP include) and `RimField.hlsl` (wind, up to 16 touchers, ripples). Without this data `RimSway` must return what it returns today, and sway 0 returns at once.
2. A comparison test between the C# and HLSL constants.
3. A client driver in `Client/Assets/Gorge/Magic/` that feeds `GorgeMagic` from events and sets the shader globals.
4. Ask the look piece for the `#include` in `Rim.hlsl` and a wind field in `RimAir`.
5. Every new file and folder under `Shared/` or `Client/Assets/` needs its `.meta`.
6. One Unity check through `Tools/Unity-Turn.ps1`, then `git push farangi HEAD:main` once checks pass (the owner approved this).
