# Characters and monsters: handoff

Branch `claude/project-thread-hkg2s0`. Push only to `farangi` (private `tianola/Farangi`), never to `origin`. After the checks pass, merge `farangi/main` and `git push farangi HEAD:main` (plan 8, rule 9). Plan: `characters.md`.

## Done

- Sculpting without Blender: `Art/Cast/figure.py` (solids on bones, surface nets in numpy, bone weights), `thin.py` (quadric decimation).
- The Gatherer (the rules call it `thief`): `Art/Cast/gatherer.py`, 24 bones, about 9k triangles. Written to `Client/Assets/Gorge/Cast/Resources/Cast/gatherer.bytes` by `python Art/Cast/gatherer.py` (about a minute).
- Pure movement in `Shared/Runtime/Gorge/Cast`: skeleton pose, two-bone reach, gait by distance walked, walk and gallop on all four, poses for come, listen, wind, tug, open, hurt, miss.
- `Client/Assets/Gorge/Cast/GorgeCastBody.cs`: builds the skinned mesh at run time and poses it from `act`. Compiled against the Unity DLLs with dotnet. Never run inside Unity yet.
- 17 tests in `Tests/Gorge/Cast`.

Pictures without Unity: `CAST_POSES=<file.json> dotnet test Tests/StorybookFarm.Tests.csproj --filter FullyQualifiedName~CastTests`, then `python Art/Cast/look.py <gatherer.bytes> out.png <file.json>`.

## Differences from the plan's file table

The movement maths is in `S/Cast` (tested with dotnet), not `C/Cast`. There is no `E/Cast` build step so far: the figure is read from Resources.

## Next

1. Hook into `C/GorgeRigs.Foes` (not ours, asked the coordinator): for `f.kind == GorgeGame.Thief` use `GorgeCastBody.Make("gatherer", material)` and call `Show(f.act, beat, step)` after moving it.
2. See it in Unity (queue `Tools/Unity-Turn.ps1`), commit the `.meta` files, check shader and colours.
3. Argyro and the six neighbours with their stances and the ten o'clock gesture (`characters.md` 9, step 4), then steps 5 to 10 and the six magic deliverables.
