# Town level: build handoff (for Codex or a later session)

Plan: `Docs/Design/gorge/town.md` (section 12 = step list). Branch `claude/project-thread-a2gyrc`, push to the private remote `farangi` only.
When all gorge tests pass: `git fetch farangi`, `git merge farangi/main`, test again, `git push farangi HEAD:main` (never force, no PR).
Own files only: `Levels/Town` under Shared, Client, Editor, Tests. Commit by file name, never `git add -A`, never `git stash`.
One Unity at a time across threads (`Tools/Unity-Turn.ps1`); after Unity `git checkout -- Client/ProjectSettings Client/Assets/Settings`.

## Done
- Step 1, map: `Shared/Runtime/Gorge/Levels/Town/TownPlace.cs` (x -60..60, y -6..-44; square with table and seven chairs, roofs and mast, pier, quay, hatch road, Dark quarter with six windows, east terraces). Tests in `Tests/Gorge/Levels/Town/TownPlaceTests.cs`.
- Gates `town.bridge`, `town.plank`, `town.hatch` exist as trials in `TownLevel.cs`; each opens on the flag `<gate>.done`. Nothing sets those flags yet.

## Next
2. TownRig: three counterweights and the hatch (also gate `ropeDown` with `p.Bar`, plus `Solve` so the bot can pass).
3. Pin, plank, drain, beam. 4. Bucket and brake. 5. TownBreath (windows, jar). 6. TownFoes on `GorgeFoe` (fights are on farangi/main 261dd64).
7. Bridge and TownTable. 8. TownWire hook. 9. Chair-basket shortcut. 10. Fysero and secrets. 11. TownBot. 12. View and scene, then Make/Windows, pictures.

## Notes
- The long way to the Dark quarter is down a ladder and up another on purpose: a breath jar must not go on a ladder, so the planks matter.
- Test: `dotnet test Tests/StorybookFarm.Tests.csproj --filter Gorge`. Fight check: `Art/Gorge/play.ps1 -Mode '-gorgeFight <kind> -gorgeAt <spot>' -Pictures <dir>`; turn vsync off for hidden windows.

## State 2026-12-27
Done and tested (106 Town/Map/Deep tests pass): TownPlace (map), TownRig (three weights, hatch), TownBreath (jar pendulum, six shutters). Table moved to x=-11 (GorgeThings keeps two small cafe tables west of it). Spot town.mast removed. Resident positions were sent to the characters thread. Still to do: rooftop interactions, bucket/water for the brake, missions + seven plates, TownFoes on GorgeFoe (fights are in farangi/main), bridge, TownWire hook, TownBot (bot cannot pass town gates yet), view + scene, Unity pictures.

## State 2026-12-27, later
Also done and tested: TownFoes (wheezers), TownTable (seventh plate), TownWorks (rooftop plank slide, three planks + knot, leaking bucket on the brake). Pushed to farangi/main up to the table. Left: hook + Fysero boss, shortcut and secrets, TownBot/Solve, client view and editor scene, Unity pictures. Final models, textures and light wait for the new art style (another thread).

## Paused 2026-12-27 (user asked to pause everything)
Where it stopped: branch claude/project-thread-a2gyrc is pushed; farangi/main does NOT yet have TownWorks or the missing .meta files of the Town level (commit da8f587, the coordinator asked for those first). Town, Cast, Deep and Map tests passed (221) after merging main at 1780fae; a full gorge run after that merge was cut off by a timeout (271 passed, none failed). On resume: fetch and merge farangi/main, run all gorge tests (run in background, it takes about 10 minutes), push HEAD:main, then tell the coordinator. After that: hook and Fysero boss, TownBot/Solve, view and scene, Unity pictures. Resident positions are now in GorgeCrowd (Here, Trod, Rustled, Breathed, Returned).
