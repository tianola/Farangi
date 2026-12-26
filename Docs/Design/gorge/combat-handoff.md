# Fights handoff

2026-12-26. Steps 1 to 3 of `combat.md` section 12 are written and tested with `dotnet`, on `claude/project-thread-djv5fd`. No Unity run yet. Step 4 comes next, then stop and report.

| Step | State |
| --- | --- |
| 1. A fight in every level | done |
| 2. A beat for every place | done |
| 3. Who sees and hears you | done |
| 4. Theft and the pull | not started |

## What a level does to have its own fights

Nothing is required: every level already has a beat, a number of attackers, a warning and a waking place in `GorgeArena.Usual`. A level that wants its own implements `IGorgeFights` and returns a `GorgeArena` (`Shared/Runtime/Gorge/Foes/GorgeArena.cs`). The base files stay untouched.

- `Beat`, `Together`, `Warn`, `Takes`: pulse, attackers at once, shortest warning, which sense is taken.
- `Pulse(g, at)` when the beat depends on the place or on the state. Host and guest both ask it.
- `Safe(g, at)` for corners without fights, `Wake(g, p)` for the waking place.
- `Foes` for its own kinds, each a `GorgeFoe` with `Kind`, `Life`, `Step` and, if a blow does something special, `Struck`. One object serves every game, so what a foe remembers goes in its `FoeState`.
- `game.Rouse(kind, at, of)` wakes one. A kind that nobody wrote throws.

`Tests/Gorge/Foes/GorgeArenaTests.cs` has a complete small level (`Yard`) that does all of this.

## Rules that hold now

- A foe has a `level` and only sees players in it. An empty level keeps its foes for two seconds, then they go.
- Losing wakes you at your own shelter in that level, else where the arena says, else at the last telephone or `wake` spot you walked past, else where you came in. All are places you have already stood in, so losing opens nothing. It no longer changes `deepest` or the `party` flag.
- The twin waits where the face was lost. The place is saved as the mark `foes.twin.<player>`.
- The window of a beat is .11 s at the kick and .30 s at four seconds; tuning adds .06.

## Seeing, hearing and turns (`GorgeNotice.cs`)

- `game.Seen(foe, player)` gives 0 to 1. A level adds what it knows through its arena: `Light` (lamps, fog, moon), `Eyes` (charms), `Ears` (how far noise carries). No level writes a second rule.
- A foe busy with its own work calls `Notice` in its `Step`. It returns a player once the foe has made them out. `Uneasy` gives the place it is suspicious of before that.
- `HoldBreath` and `Breathe` belong to the town's magic: the rule is here, the town decides who has learned it and which button does it. `WearFace`, `Bare` and `Masked` are the same for the sea. Whistling must ask `Masked` first; that check is not in `Whistle` yet, because the file is not ours.
- Every blow calls `Sounds`. `FoesLevel` (one added word in `GorgeLevels.All`) carries it to the foes, so levels only call `game.Sounds` as before.
- `MayAttack` hands out turns: `Together` from the arena, one more for each friend in the level, six at most. Whoever is refused calls `Circle`.

## Watch out for

- Blows with weight (`GorgeSwing`) are step 5, not part of this slice. The controls piece is changing hand input in `C:/DATA/Games/Farangi-Codex`, so agree on `hx`, `hy` there before step 5.
- `characters.md` (`claude/project-thread-hkg2s0`) appeared after `combat.md` was written and has not been compared with it.
- Creature reasons and speech come from `story.md` 1.6 and 2.3. The freetekno Hands never tie a knot or touch a rope.
