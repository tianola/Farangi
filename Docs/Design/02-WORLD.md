# World of the sample

![Map of the sample](images/map-sample.jpg)
![Map of the district](images/map-district.png)

`tools/layout.py` is the source. It writes [sample-layout.json](sample-layout.json) and reports overlaps, buildings on roads, unreachable doors, dead ends, roads that climb too steeply or run into the sea, and any thing to do that nobody can walk to from the farm. Today it reports no problems. Change the script, never the JSON.

What there is to do at the numbered places is in [07-THINGS-TO-DO.md](07-THINGS-TO-DO.md).

## Where it goes and why

The valley stays where it is and stays flat. The world grows from a 600 m square to a rectangle: x from -900 to 300, z from -300 to 300. The final 1.5 km world can grow around it without moving anything.

West is the only free side: between the Wood and the Meadow there is a gap that no seed closes. It also puts the water and the evening sun behind the city when the chase starts; `Atmosphere` must let the sun go down in the west. Rooms are built far to the east (positive x), so they are not in the way.

The small cluster at (52..68, -62..-55) with forge, office, pumps, dealer and police stays and keeps its rules. In the sample its signs call it the valley workshops, so there is only one place called city.

## Five kinds of country

Each has its own shape, road and reason to go. A player should be able to say where they are from one glance.

| | Shape | Road | What it is for |
| --- | --- | --- | --- |
| Mountain | Summit road at 55 m, hairpins, bare rock and pines | 879 m over the top, 80 s by the paper estimate | View over the whole world, the timed descent |
| Headland | Cliffs, 13 m above the sea, lighthouse | 397 m loop | Quiet, evening light, a secret |
| Beach | Sand, pier, wreck | 371 m loop | Fishing, searching, sunset |
| Quarry and old airstrip | Pits, dirt, wide open ground | 414 m track | Driving for its own sake |
| River gorge | Steep banks, waterfall in the north, ford in the south | Bridge above, ford below | Halfway mark, shortcut, cave |

No spot on any road is more than 128 m from something to do (printed by `layout.py`; work on the farm and in the shops counts).

**Landmarks pull the player on.** The lighthouse lamp turns at night and can be seen from the city and the summit. The tower stands against the sky above the quarry. The summit can be seen from the highway. Nothing is marked on the map until the player has seen it or been told about it.

## Height

- Height is one function of x and z, `Ground.At(x, z)` in Shared, so server and client agree without sending it. `layout.py` holds the original (`ground`) and writes sample values into the JSON; a test compares the C# version with them.
- Both sides compute it once at load on a 2 m grid and read between the grid points. Walking and driving stay two-dimensional on the wire; the client puts feet and wheels on the ground.
- Close to a road the road's own height wins, so a wheel never meets a step. The valley east of x -110 and the city stay at 0, so farm, animals and existing places do not move.
- **Slope changes speed.** On foot 10% slower on 15°, 30% on 30°. In the car the slope adds or takes 9.8 m/s² times its sine, which makes the mountain slow going up and exciting going down.
- **Too steep is a wall.** Above 40° neither feet nor wheels get through, up or down. This keeps cliffs cliffs without falling, and the reachability check uses the same rule. Roads are always free.
- **Jumps** exist only at the marked quarry ramps, see 07. Elsewhere the car stays on the ground.

## The road

| Part | Length | Purpose |
| --- | --- | --- |
| Farm gate to city gate | 608 m, and 765 m from the farm to the restaurant door | Learn to steer on wide bends before the first corner. Rises 10 m to the bridge and falls to the sea, so the city appears below the player |
| River bridge, x -300 | one narrow landmark | "Halfway". A roadblock spot for later stars |
| Canteen, x -404 | rush delivery | A reason to leave the city again. The mountain road starts here |
| Ford track, x -128 to -404 | 4 m wide, rough | Slower than the highway by design. It avoids the bridge, and patrol cars do not take it |

## The district: Old Market

Three by three blocks, 210 × 180 m between street centres, 31 buildings. Streets are 11 m wide with 7 m of carriageway, alleys 3.6 m. The pickup is 1.8 m wide.

- **Landmarks seen from every side:** the terracotta market hall in the middle, the water to the west, the bank's flat roof to the north. A player can say "left at the hall".
- **Loops, no dead ends:** a chase never ends because the map did. Two country loops now leave the city, so a chase can spill out to the headland or the beach.
- **Hiding places:** market hall, behind the car wash, container yard, north court, behind the canteen. The lock-up is deliberately 40 m from the nearest one.
- **Drops A to D** lie on four different streets, so the courier job teaches the chase without saying so.

## Collisions

Server and client use the same shared shapes, built from the layout file and from the scenery generator for trees: axis-aligned boxes for buildings, circles for trees and posts, capsules for fences, and the too-steep cells of the height grid. A grid of 12 m cells finds neighbours. People are circles of 0.35 m. This also closes the open item that players walk through buildings and trees.

**Trees first need two changes.** `WorldGen.Props` is client code that uses Unity types, so the server cannot know where a tree stands. And it scatters scenery over every chunk outside farm and village, which would put trees on the highway and inside houses. Task 0 moves the generator to `Shared/Runtime` without Unity types, with the same result for the old valley, and makes it skip roads (half width plus 3 m), the district, points, activities, hiding places, the sea, the river and steep ground. A test checks it for 100 seeds.

Three rules keep it safe with old saves: a player who starts inside a shape is pushed to the nearest free point, a push never crosses another shape, and beds, animals and the farm yard keep today's behaviour until they are listed one by one.

## Life in the streets

| | How many | Who computes it |
| --- | --- | --- |
| Traffic cars | 8 in the district, 3 on the highway | Server, on loops of the road graph; they brake for anything in front |
| Patrol cars | 1 on its round, 1 more in reserve | Server |
| Bystanders who can witness | 6 | Same function of time and seed on both sides, nothing on the wire |
| Other walkers | up to 14, fewer on phones | Client only, for looks |

Movers farther than 150 m from the viewer are not sent. By estimate 13 movers of about 90 bytes add 1.2 KB. The most recent figure in `Docs/PERFORMANCE.md` and the 40 KB test limit leave room, and the budget test has to prove it.

Shops: restaurant 11:00 to 22:00, depot 08:00 to 20:00, bank counter 08:00 to 16:00, bank machine and pumps always.

## What seeing the horizon costs

Today the client builds 5 × 5 chunks of 12 m around the player, because the camera looks down. A camera behind or inside the player's head sees the horizon, and from the summit it sees everything.

| Distance | Shown |
| --- | --- |
| 0 to 80 m | Full models, terrain on the 2 m grid, shadows to 60 m on PC and 35 m on phones |
| 80 to 260 m | Buildings as one merged mesh per block, trees as crossed cards, terrain on a 4 m grid |
| beyond | Whole terrain on an 8 m grid (150 × 75 cells, 22,500 triangles), a simple shape for lighthouse, tower, bridge and city, haze |

First limits, to be corrected by the first phone run: 60 frames a second on the PC at 1080p; 30 on a mid-range Android phone with at most 150 draw calls, 250,000 triangles in view, and no frame above 50 ms while driving through the gate or standing on the summit.
