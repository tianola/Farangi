# Farangi: continue here

Updated 2026-12-26, 12:15, by Claude. **Start here**, whichever agent you are. The table links to the owning branch for each piece. Earlier Codex notes remain at the end for history.

This page describes the work. It gives no permission: what you may do comes from what the user tells you in your own session. The user said on 2026-12-26 that Codex carries on when Claude reaches its usage limit, and asked for these pages to be kept ready for that.

## Who works now

**Claude continues since 2026-12-26, 12:00**, because Codex reached its usage limit. Codex worked from 07:30 to 07:58 on the controls only.

| Who | Has | Where |
| --- | --- | --- |
| Claude, controls thread | Controls and physics. The rowed boat, the weight of a step and landings are in main since 17:08 (save 2, network 8). Next in its plan: steps 8, 4, 5, 9, 6, 10, 11 | `claude/project-thread-y98yew` (`cd3ec5f` holds the draft of Codex) |
| Claude, fights thread | The fights. Steps 1 to 5 are in main. Steps 6 to 10 are on the branch and wait for a Unity build | `claude/project-thread-djv5fd`, `combat-handoff.md` |
| Claude, base thread | `main`, this page, shared files that belong to nobody else | `claude/project-thread-rqnc5y` |
| Claude, sound thread and Rust thread | Sounds in Unity, and Rust in Unity. Both build now. The Rust thread also has the fix for the random CI failures | `sound/own-sounds`, `claude/project-thread-wlut10` |

`C:/DATA/Games/Farangi-Codex` still has the original uncommitted files of Codex. Do not clean or reset that folder. Before you take a piece from this table, look at the newest commits of its branch: a thread may have moved on since this page was written.

**Sound on this PC, 2026-12-26.** Voicemeeter was installed at 12:57 without a restart. Every run after that logs `FMOD failed to initialize the output device` and plays into nothing. Checks from that time prove which sounds are chosen, not that they come out. Search the player log for `FMOD failed` before you trust a check of sound, and leave the sound settings of the PC to the user.

## If you have just taken over

1. Read this page, then `Docs/Design/gorge-base-handover.md`. It says what the base holds and how a piece starts.
2. The base is finished and in `farangi/main`. The next work is step 1 of "Order after the base".
3. See who has Unity: `powershell -File Tools/Unity-Turn.ps1 -Show`. Wait for the turn, never close another agent's Unity.
4. Take the next piece from "Order after the base", in its own worktree and branch, and merge `farangi/main` into that branch first.

## The pieces

All branches are on the private repository `tianola/Farangi` (remote `farangi`). A handoff is a file on that branch. Where only a plan exists, the plan is the handoff. Checked on 2026-12-26 at 07:25 local time.

| Piece | Branch | Read | State | Waits for |
| --- | --- | --- | --- | --- |
| 0. Shared base | `claude/project-thread-rqnc5y` | `Docs/Design/gorge-base-handover.md` | **Done, in `farangi/main`.** Rules, client, one scene for each level, Unity queue, file ownership and skills | nothing |
| Controls and physics | `claude/project-thread-y98yew` | `Docs/Design/gorge/controls.md` on the plan branch, `Docs/Design/gorge/controls-handoff.md` on main | Separate hands, immediate movement, the boat rowed and tied by hand, and a run with weight are in main. The rest of the plan is not | nothing |
| Fights | `claude/project-thread-djv5fd` | `Docs/Design/gorge/combat.md`, `Docs/Design/gorge/combat-handoff.md`, both on main | Steps 1 to 5 done: a fight in every level, rhythm, sight and sound, theft and pull, blows with weight. Played in the built game in the town and the forest with `-gorgeFight thief`. Steps 6 to 10 written and tested on the branch, not built in Unity | the build and `-gorgeFoes`, then steps 11 to 13 |
| Farm | `gorge/farm` | `Docs/Design/gorge/farm.md` | Plan | nothing |
| Hanging town | `claude/project-thread-a2gyrc` | `Docs/Design/gorge/town.md` | Plan | nothing |
| False fronts | `gorge/fronts` | `Docs/Design/gorge/fronts.md` | Plan | nothing |
| Freetekno | `claude/project-thread-t9nlj8` | `Docs/Design/gorge/rave.md` | Plan. **Before building it, read all the shared plans in full** (story, progression, characters, combat, controls, magic): its writer had read only parts of them | the controls and the first steps of the fights |
| Upside-down forest | `claude/project-thread-f2qequ` | `Docs/Design/gorge/forest.md` | Plan | nothing |
| Backstage | `claude/project-thread-4pwxlf` | `Docs/Design/gorge/stage.md`, `stage-handoff.md` | Plan. Codex's changes were checked, its three open choices are decided, all committed | nothing |
| Mute sea | `gorge/sea` | `Docs/Design/gorge/sea.md` | Plan | the boat of the controls piece |
| Bottom and endings | `claude/project-thread-np0ka6` | `Docs/Design/gorge/bottom.md` | Plan | the other levels |
| Cliff houses (new) | `claude/project-thread-b4yqbx` | `Docs/Design/gorge/houses.md`, `houses-handoff.md` | Plan: a way between the houses of the cliff, through hatches and passages in the rock. One new story fact in it still needs an answer (its handoff) | nothing |
| Story | `claude/project-thread-8cb5bd` | `Docs/Design/gorge/story.md` | Plan, the source for every name and secret | nothing |
| Missions, tools, difficulty | `claude/project-thread-wck555` | `Docs/Design/gorge/progression.md` | Plan | nothing |
| Characters and monsters | `claude/project-thread-hkg2s0` | `Docs/Design/gorge/characters.md`, `characters-handoff.md` | The Gatherer, Argyro and the six neighbours have bodies and moves, in the game. The Gatherer answers the pull of the thread. Next: steps 5-10 of characters.md | nothing |
| Magic and living world | `gorge/magic` | `Docs/Design/gorge/magic.md` | Plan | nothing |
| Textures and light | `gorge/look` | `Docs/Design/gorge/look.md` | Plan | nothing |
| Own sounds | `sound/own-sounds` | `Docs/Design/gorge/sound-handoff.md`, `Art/Sound/README.md` | In the game, in a dark and surreal version. Build and tests pass, nobody has listened yet | nothing |
| Freetekno music in Rust | `claude/project-thread-wlut10` | `Docs/Design/gorge/rust-handoff.md`, `rust.md` | Music and live sound desk are done and tested, not in the game yet. The freetekno console has to use `Shared/Runtime/Native/SoundDesk.cs`. CI fails at random because `ContractLayoutTests` takes the threads that the test servers need. The fix is ready on the branch | nothing |
| Phone build | `claude/gorge-10-mobile` | `Docs/Design/gorge/mobile.md` | Plan | the user at the Windows admin prompt |

## Order after the base

1. Controls and physics.
2. Combat steps 1 to 5: a fight in every level, rhythm, detection by sight and sound, theft and tug, blows with weight (done 2026-12-26).
3. Connect the original dark, surreal sound set in Unity.
4. Connect the Rust sound desk in Unity.
5. Characters and magic.
6. Levels one at a time, keeping Bottom last among the levels. Use the linked story, mission and visual plans as each level requires them.
7. Cliff houses, starting with `claude/project-thread-b4yqbx:Docs/Design/gorge/houses-handoff.md`.
8. Mobile build. The Windows administrator prompt requires the user at the computer.
9. Play from the first day to every ending alone and together, balance, then release a new version in `Play/Farangi`.

The user set this order at takeover. Fetch and check the piece branch for new commits before work starts. Record each verified step in its handoff and this page in the same commit, then push the fast-forward to `farangi/main`. Routine decisions belong to the piece owner. Ask the user before changing the game's direction, story or core mechanics.

Split a piece into specialist assignments with separate file ownership. Input, boat physics and gait were separate controls assignments. Coordinate their shared state and merges before running Unity. A later piece can be read in advance, but integration and publication follow the order above.

Who owns which file, and how a level is built: section 8 of `Docs/Design/09-GORGE-PLAN.md`. Thirteen guides for the work are in `.claude/skills/`, described in `Docs/Design/gorge/skills.md`.

## Rules that hold for everybody

1. Push only to `tianola/Farangi`. `tianola/StorybookFarm` is public: push nothing there. No pull requests.
2. One Unity process at a time on this computer. The scripts queue by themselves; `Tools/Unity-Turn.ps1 -Show` says who has the turn. Close only programs you started.
3. One writer for each file. Work in the piece's own worktree and branch, and stage files by name, never `git add -A`.
4. Free downloads are approved. Purchases, credit-spending generation, new accounts and any exposure of the server to the internet need the user's own yes.
5. Everything in the game is original. Take ideas from Kena, Made in Abyss and real sound systems, never names, drawings or music.
6. Keep game rules (`Shared/Runtime/Gorge`) apart from the look (`Client/Assets/Gorge`), so that the art style can still be replaced.
7. Never touch `Play/Farangi-farmes` (real farms), `Artifacts/corner-source`, the user's Downloads, or another agent's uncommitted files.
8. Say what was checked and what was not. After each finished step: update the piece's handoff, commit, push.
9. Each piece puts its own work in `main` of the private `tianola/Farangi` when its checks pass (decided by the user on 2026-12-26). First merge the newest `farangi/main` into the branch, then run the checks on the merged code, then `git push farangi HEAD:main`, never with force. If the push is refused, somebody was faster: start again from the merge.

---

# Notes of Codex, 2026-12-26 (kept as written)

The state, the branch inventory and the planning queue below are superseded by the table above. The three open choices of the backstage are decided.

Updated 2026-12-26. Shared entry point for Codex and Claude.

## Current authorization

The user requested completion of unfinished existing plans, one at a time. Reconcile already agreed decisions. Ask the user before introducing a new design decision or extending scope. Preserve existing work. No push. Implementation is outside this planning pass.

Use specialist agents with explicit file ownership. Use a capable model for cross-plan reasoning and a cheaper model for inventory and routine documentation. This session uses GPT-6.3 Astra for Stage reconciliation and GPT-6 Luna for the read-only inventory. The current environment supports four simultaneous agents including the coordinator. Keep the 19 work areas as separate assignments and handoffs, scheduling them within that limit.

One agent writes each file. Read-only checks may run alongside the current planning task. Each handoff records source commits, changed files, validation, unresolved decisions and the exact next action. Memory and handoffs use English. Existing Greek design prose retains its language.

## Source of truth

- Agreed overall design and original dependency order are in `Docs/Design/09-GORGE-PLAN.md`.
- Shared-base implementation handoff is `Docs/Design/gorge-base-handover.md` at `adb2533`, branch `claude/project-thread-rqnc5y`.
- This worktree is `C:/DATA/Games/StorybookFarm/.claude/worktrees/silly-chandrasekhar-022f84`.
- Private Farangi main is `6aa7dbf`. Base commit `adb2533` already exists on the private branch, but is not integrated into main.
- Read individual plans from their owning branches. Most are absent from main. Do not treat their absence from main as a missing plan.
- Older `.memory` notes describe StorybookFarm and are superseded for the current Farangi task by this document and the base handoff.

## Planning queue

1. Stage reconciliation with the full shared plans and existing coordinator decisions. Owner worktree `practical-cori-14eeff`, branch `claude/project-thread-4pwxlf`, base `3d4834a`. Work in `Docs/Design/gorge/stage.md`. Record result in `stage-handoff.md` beside it.
2. Rave full-plan consistency review. Its previous agent explicitly reported only a partial read of the shared plans. Owner worktree `mystifying-kare-5ea974`, branch `claude/project-thread-t9nlj8`, base `7ffb96d`.
3. Resolve only additional evidenced planning omissions from the inventory. Any choice without an existing agreement goes to the user.

## Implementation checkpoint for later

The base rules exist. Claude reported 783 passing .NET tests. This session has not rerun them. Unity adaptation, per-level scenes, shared Unity lock, skills and licenses, ownership-table reconciliation, and build/play verification remain in the base handoff. The expanded levels wait for that checkpoint. Sounds and the Rust music module also await integration.

## Preserved local state at takeover

- Base worktree was clean before this documentation pass.
- Main StorybookFarm worktree had 793 untracked files, primarily QA artifacts, temporary files and skills.
- Farangi-build reported eight modified Unity settings files. Seven have line-ending differences, while the URP asset has two removed references.
- An older worktree has an untracked screenshot.
- No active local branch contains commits absent from both current remotes. Four older StorybookFarm commits remain only in the local reflog.

Recheck Git status on arrival. Never clean, reset or overwrite these files as part of resuming work.

## Branch inventory

Branches below are private Farangi tracking refs checked on 2026-12-26. Plan presence does not establish implementation completion.

| Branch | Commit | Plan or handoff |
| --- | --- | --- |
| farangi/claude/gorge-10-mobile | 13da69e | Docs/Design/gorge/mobile.md |
| farangi/claude/project-thread-4pwxlf | 3d4834a | Docs/Design/gorge/stage.md |
| farangi/claude/project-thread-8cb5bd | 6f4be96 | Docs/Design/gorge/story.md |
| farangi/claude/project-thread-a2gyrc | 56c7ae4 | Docs/Design/gorge/town.md |
| farangi/claude/project-thread-djv5fd | 60ba613 | Docs/Design/gorge/combat.md |
| farangi/claude/project-thread-f2qequ | f3db1cd | Docs/Design/gorge/forest.md |
| farangi/claude/project-thread-hkg2s0 | 6db2d58 | Docs/Design/gorge/characters.md |
| farangi/claude/project-thread-np0ka6 | 093af7a | Docs/Design/gorge/bottom.md |
| farangi/claude/project-thread-rqnc5y | adb2533 | Docs/Design/gorge-base-handover.md |
| farangi/claude/project-thread-t9nlj8 | 7ffb96d | Docs/Design/gorge/rave.md |
| farangi/claude/project-thread-wck555 | 6f66b74 | Docs/Design/gorge/progression.md |
| farangi/claude/project-thread-wlut10 | 87f5c97 | Docs/Design/gorge/rust.md |
| farangi/claude/project-thread-y98yew | d3e46ed | Docs/Design/gorge/controls.md |
| farangi/gorge/farm | 0542aaf | Docs/Design/gorge/farm.md |
| farangi/gorge/fronts | f861c66 | Docs/Design/gorge/fronts.md |
| farangi/gorge/look | 0d33bae | Docs/Design/gorge/look.md |
| farangi/gorge/magic | a72205d | Docs/Design/gorge/magic.md |
| farangi/gorge/sea | c03af09 | Docs/Design/gorge/sea.md |
| farangi/sound/own-sounds | f8fb111 | Art/Sound/README.md |

## First planning step result, 2026-12-26

Stage reconciliation with the recorded shared decisions is complete locally in `practical-cori-14eeff/Docs/Design/gorge/stage.md`. Read the adjacent `stage-handoff.md` for source commits and unresolved decisions. Three choices remain for approval: the interval between gear beats, how a squeaking moon can follow the mandatory oil mission, and whether to specify contents for the older open-front house and hatch. The current pass preserves the oil prerequisite and assigns no new rewards. Rave full-plan review is the next independent planning task. Changes remain uncommitted. No new gameplay tests were run. Documentation diff checks pass.
