# Stage (backstage and moon) handoff

Updated 2026-12-26. Written so Codex or a new Claude thread can continue if the current one stops.

## Where the work is

- Folder: `C:\DATA\Games\StorybookFarm\.claude\worktrees\practical-cori-14eeff`
- Branch: `claude/project-thread-4pwxlf`. Push only to remote `farangi` (tianola/Farangi, private). Never push to `origin` (public). No pull request.
- Plan: [stage.md](stage.md). Phase 1 (plan) is done. No code and no Unity work exists for this level.
- Talk to the user in Greek. Docs for the game are in Greek, handoffs in English.
- Own files only (`Levels/Stage`, `stage*.md`). Ask piece 0 for shared-file changes. One Unity at a time across threads. Stage files by explicit path, no `git add -A`, no `git stash`.

## Sources the plan was checked against

All under `Docs/Design/gorge/` on the matching `farangi` branches.

| Source | Commit |
| --- | --- |
| `story.md` | `6f4be96` |
| `progression.md` | `6f66b74` |
| `characters.md` | `6db2d58` |
| `combat.md` | `60ba613` |
| `controls.md` | `d3e46ed` |
| `magic.md` | `a72205d` |
| `forest.md` | `f3db1cd` |
| `sea.md` | `c03af09` |
| `fronts.md` | `f861c66` |
| Base preview (not `farangi/main`) | `adb2533` |

## Decided on 2026-12-26 (the user delegated these, following story.md and progression.md)

- Gear beat: every 1.2 s, every fourth beat strong, window about 0.17 s via `GorgePulse`. A starting number for the auto player to tune (stage.md §4γ).
- Moon squeak: the mandatory oil mission covers the three rope pulleys only. The moon axle at `fly3` is separate and optional, with one dose of oil left. Lowering the moon without oiling it sets `owed.squeak`; oiling it later clears it (§5).
- Old hideouts: `stage.house` (paper face, the seamstress's pattern with your measurements over an older one marked «ΟΡ.») and `stage.hatch` (oar, the fallen sky and the untied counterweight). Neither gives a charm (§6). `story.md` §5 lists only `stage.faces`; the story owner may want to add these two rows.
- One hook for the whole game: the town hook, its pole form from the fronts, and a third form with a second `pulley` that is not required (§4α).

## Next (phase 2)

Wait until piece 0 is on `farangi/main` and the coordinator releases building. Then:

1. Compare the final base with the preview. The preview still ends the moon at `jetty1` in `SeaLevel`: agree the join with Sea, the `lost` positions with Combat and the mission IDs with Progression.
2. Check that the previous day's actions and recorded route can drive the paper replay.
3. Start with `StageRig` and its tests (stage.md §12), without Unity.
