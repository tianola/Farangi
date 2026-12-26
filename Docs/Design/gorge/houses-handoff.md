# Houses handoff

Read this first, then `Docs/Design/gorge/houses.md` (the plan, in Greek). Project-wide rules: `Docs/Design/farangi-continuation.md`.

Branch: `claude/project-thread-b4yqbx`, based on `claude/project-thread-rqnc5y`. Push only to `tianola/Farangi` (remote `farangi`, private), never to `origin` (public). No pull request. Stage files by name.

Local worktree: `C:\DATA\Games\StorybookFarm\.claude\worktrees\silly-diffie-09c26b`.

## Decided
- Goal (user): most cliff houses can be reached by secret parkour routes, entered and searched, with enemies, trapdoors into the mountain and passages.
- Common system, access types, hatches, passage limits, houses per level, file ownership: houses.md.
- Six hatches under the six neighbours' houses plus a nailed one under the farm house lead to rope posts. Coordinator's decision, 2026-12-26; the user can still reverse it. Opening order and spoiler check: houses.md, section 9.
- New folders: `S/Houses/`, `C/Houses/`, `E/Houses/`, `T/Houses/`.

## State
- Plan written and pushed. No code, Unity not opened, nothing tested.
- `farangi/main` was at 6aa7dbf on 2026-12-26: piece 0 (base) is not there yet.

## Missing
- Ownership row for the new folders in `09-GORGE-PLAN.md` section 8 (base's file, ask, do not edit).
- Story facts and items listed in section 9; farm requests in the same place.
- Data format of the house description and the detailed first house (rooms, route, mechanism). Write these after checking what the base offers.

## Next step
Wait until the coordinator says piece 0 is in `farangi/main`. Then merge it, check whether `GorgePlace.Hole` gives usable floors and ceilings, and build one complete house (farm fold or shed). Until then do not open Unity or touch shared code.
