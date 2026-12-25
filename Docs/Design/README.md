# The 15-minute sample: design

Step 3 of the approved plan. Written 2026-12-24 against commit `20f31e1`. Status: proposal, nothing here is built. Second version the same day: new look, three cameras and a new map after the owner refused the first look and asked for first person and a richer world.

The sample proves one sentence: *you wake on an indebted farm, and by nightfall you have driven to the city, earned, been chased, and paid.* If that quarter of an hour is not fun, the bigger world is not worth building.

| File | What it settles |
| --- | --- |
| [SUMMARY_EL.md](SUMMARY_EL.md) | One page in Greek for the owner |
| [01-SAMPLE.md](01-SAMPLE.md) | The 15 minutes beat by beat, and the rules of each mechanic |
| [02-WORLD.md](02-WORLD.md) | Map, mountain, coast, roads, district, collisions, traffic |
| [03-LOOK-AND-CAMERA.md](03-LOOK-AND-CAMERA.md) | The chosen realistic look and what it needs in Unity, first person and the two other cameras |
| [04-NUMBERS.md](04-NUMBERS.md) | Every tuning number with its reason, and what the paper checks showed |
| [05-HUD.md](05-HUD.md) | Touch, keyboard and gamepad |
| [06-BUILD-PLAN.md](06-BUILD-PLAN.md) | Tasks for parallel threads, with the files each one owns |
| [07-THINGS-TO-DO.md](07-THINGS-TO-DO.md) | Seventeen places in four kits, and grandfather's motorcycle |
| [sample-layout.json](sample-layout.json) | Roads, heights, buildings, points, activities and hiding places as data |

`tools/` holds the scripts behind the pictures and numbers. They need Python with Pillow and numpy.

```
python Docs/Design/tools/layout.py    # checks the map, writes sample-layout.json and the two maps
python Docs/Design/tools/balance.py   # driving, chase, money and debt on paper
```

`tools/hud.html?view=phone-farm`, `phone-car` or `pc-chase` draws the HUD mock-ups. `images/targets/` holds generated target pictures, not screenshots.

## Pillars

A change that weakens one of these is refused, however good it looks.

1. **The farm is home, the city is the reason to leave.** What you grow sells for half as much again in the city.
2. **Money in your pocket is not safe yet.** The way back to the bank is part of the job.
3. **You choose the risk.** Trouble always starts with something the player did.
4. **A bad day costs something and never ends the game.**
5. **You are in it, not above it.** Every part of the sample must be playable in first person and in the close camera.
6. **There is always something in sight worth a detour.**
7. **One thumb is enough to steer.** If a manoeuvre needs a mouse, the sample does not contain it.

## Decided here, open to change

These follow from the approved plan or can be undone in one file, so the build may start on them.

- The city lies west of the farm, 765 m by road to the restaurant, so the sun sets over the water behind the streets while the chase runs.
- The old coins become the farm's shared bank account. Cash in the pocket is new and personal.
- One illegal choice, and an honest way to reach the same instalment.
- All names of people, city and district are working titles.

## Decided by the owner

- 2026-12-24: the look is **1, realistic** (03).

## Still for the owner

- The first finished corner, beside its target picture, before more models are made or bought.
- A yes before each purchase or download.

## The gorge game

- `08-GORGE-BASE.md`: what is built. `09-GORGE-PLAN.md`: the plan for the whole game, in Greek for the owner, and how the work is split.
