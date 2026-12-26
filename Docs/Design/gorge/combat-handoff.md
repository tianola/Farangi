# Fights handoff

2026-12-26. **No combat code has been written.** Only the plan exists: `combat.md` on `claude/project-thread-djv5fd`. The branch holds two documents, nothing half built, and merges into `farangi/main` (`8502601`) without conflicts. The Unity turn was never taken for this piece.

Codex takes over from here. Start in a fresh worktree from `farangi/main`, bring in this branch, and read `combat.md` sections 4, 5, 8, 10 and 12. `GorgeFight.cs` and `GorgeFighter.cs` belong to this piece.

## Next: steps 1 to 4 of section 12, then stop and report

All four run with `dotnet`, without Unity. The level threads build their foes on top of them.

**Step 1, a fight in every level.** What keeps fights inside the party today, read in `8502601` and not yet run:

| Place in `GorgeFight.cs` | Today | Needed |
| --- | --- | --- |
| `Fair` | requires `GorgeMap.Party(p.body.At)` | the area of the level the foe lives in |
| `Fights` | clears every foe when `AnyAtParty()` is false | clear only the foes of levels with nobody in them |
| `switch (f.kind)` in `Fights` | an unknown kind falls to `default: Steal(f)` | a registry of kinds (`GorgeFoe`), so a level can add its own |
| `Fall` | always wakes you at `GorgeMap.Crowd`, lowers `p.deepest`, sets the `party` flag | the wake point of the level (table in section 8), and no change to depth or gates |
| `BeatOf` and `Beats(PartyBeat)` | two beats only, party and own | the level gives its beat (step 2) |

`GorgeGame.Mend` already knows `p.rest` and `Refuge`, so look there first for the "own shelter" wake point. `GorgeLevel` has no member for a fight area, beat or wake point. It belongs to the shared base, so keep that addition small.

**Step 2** is `GorgePulse`. **Step 3** is `Seen` and the noise of each blow (`GorgeLevel.Noise` exists). **Step 4** is theft and the hand-over-hand pull.

The 15 tests in `Tests/Gorge/GorgeRaveTests.cs` describe the party fight as it is now. They should still pass unchanged after step 1. Add tests for: a loss in every level opens no gate, a foe in one level survives an empty party, and an unknown kind does not steal.

## Watch out for

- Blows with weight (`GorgeSwing`) are step 5, not part of this slice. The controls piece is changing hand input in `C:/DATA/Games/Farangi-Codex`, so agree on `hx`, `hy` there before step 5.
- `characters.md` (`claude/project-thread-hkg2s0`) appeared after `combat.md` was written and has not been compared with it.
- Creature reasons and speech come from `story.md` 1.6 and 2.3. The freetekno Hands never tie a knot or touch a rope.
