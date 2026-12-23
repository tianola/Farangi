# Things to do

![Map of the sample](images/map-sample.jpg)

The story takes 15 minutes. These places are for the minute after it, when the player should not want to stop, and for every drive on which they turn off the road.

**The rule that keeps it buildable:** seventeen places, four kits. A kit is one piece of code with one set of tests, a place is a row of data. A new place costs a model and a row, not a new system.

| | In the sample (12) | On the map now, built after it (5) |
| --- | --- | --- |
| **Find** | Summit, lighthouse, wreck, old tower, waterfall cave, stray dog, river ford | |
| **Race** | Mountain descent, quarry jumps | Airstrip duels, night race in the city |
| **Work** | Pier fishing, olive estate | |
| **Deal** | Your own roadside stall | Beach bar, square market, paint and tuning |

## The thread that ties them: grandfather's motorcycle

- **Purpose:** a reason to visit five corners of the map without a quest list.
- **Feeling:** "I saw something down there, let me just look."
- **Start:** a half-built motorcycle stands under a cloth in the farm shed. Uncovering it shows five empty spots and one old photograph per part. The photograph is the only hint: it shows the place, not a marker.
- **Parts:** lighthouse, wreck, quarry, waterfall cave, olive estate. They belong to the farm, so friends can split up and look.
- **Reward:** the fifth part finishes it. It is the fastest thing on the farm's roads, carries nothing, and fits through every alley.
- **Edge cases:** two players taking the same part at once: the first gets it, the second reads who did. Parts cannot be lost, sold or taken by the police. The finished motorcycle belongs to the farm and has one rider.
- **Works when:** 3 of 5 testers look for a second part without being told to.
- **Levers:** number of parts, clarity of the photographs, top speed.

## Kit 1: Find

- **Purpose:** looking around pays. **Feeling:** curiosity, then "ha".
- **Input:** be within the radius of the place and look at it, or press the main button. **Output:** the place is on the farm's map for good, plus what the table says.
- **Failure:** none. Nothing here has a timer or a price.
- **Edge cases:** a place found while chased still counts. A full bag leaves the item on the spot and says so.

| Place | What happens |
| --- | --- |
| Summit | The camera may turn freely over the whole world, and every landmark in view goes on the map |
| Lighthouse | Climb it with the main button. Lights the lamp for the night, visible from the city. Motorcycle part |
| Wreck | Lies in the sand, one crate can be opened once (20 coins **T**). Motorcycle part |
| Old tower | Shows the hidden track to the waterfall |
| Waterfall cave | Behind the water. Motorcycle part. A quiet place with its own sound |
| River ford | First crossing puts the shortcut on the map. Patrol cars will not follow |
| Stray dog | Waits near the canteen. Eats what you give it on three different game days, then moves to the farm |

**The dog** barks when a patrol car is within 60 m and out of sight, which helps in a chase and never costs anything. It rides in the pickup's bed. It cannot be hurt, lost or sold. If it is left behind it is home the next morning.

## Kit 2: Race

- **Purpose:** driving for its own sake, and a time to beat between friends. **Feeling:** "again".
- **Input:** stop on the start line and press the main button. Three seconds count down. Checkpoints must be passed in order.
- **Output:** a time, and bronze, silver or gold. Each medal pays once for each player. After that only records count: your own and the farm's best, shown with a name.
- **Failure:** missing a checkpoint shows the way back; leaving the course for 10 s or stopping for 10 s ends the run at no cost.
- **Edge cases:** no start while chased or while carrying parcels. Losing the connection ends the run. Two players may race at once; cars pass through each other during a run so nobody can block.
- **Fairness:** the server times the run from its own positions, never from the client.

| Place | Course | Medals **T** |
| --- | --- | --- |
| Mountain descent | Summit to the canteen, 433 m by the hairpins | from the scripted driver of task 1: gold 5%, silver 15%, bronze 35% slower than its time |
| Quarry jumps | Three ramps, points for length, 60 s | 20, 35, 50 m in total |

The quarry floor and the old airstrip are packed hard and count as road, not as track, so the pickup reaches full speed there. Each ramp needs a straight run of 60 m; task 2 places the three ramps and the reachability check runs again. With ramps of 20° the pickup flies about 8 m at 9 m/s and 19 m at its top speed of 17, so gold needs three good runs.

**How a jump works in a flat simulation:** at the end of a ramp, above 9 m/s, the car enters a short "air" state. It keeps its direction and speed, steering does nothing, and shared code gives the time in the air from speed and ramp angle. The client draws the arc. Landing is always on flat ground laid out for it, costs no health, and drops unsecured crates only if any are loaded.

## Kit 3: Work

- **Purpose:** honest small money with a skill in it. **Feeling:** calm hands.
- **Input:** a slow rhythm. A marker moves, press when it is in the band. Holding works too, slower, for players who cannot or do not want to time it.
- **Output:** each good press moves the work on faster and better.
- **Failure:** a miss costs time, never the reward.

| Place | Work | Pays |
| --- | --- | --- |
| Pier | Fishing with the existing rod, items and recipes. One more spot in the server's list, the rhythm decides the size | The fish |
| Olive estate | Shake the tree, gather, carry the net, about 60 s | 10 a round **T**, three rounds a game day. First round also brings the motorcycle part |

## Kit 4: Deal

- **Purpose:** a second way to sell, between the village and the city. **Feeling:** "my own shop".
- **The stall:** stands empty at the highway, 150 m from the farm. Put up to four crates on it. A passing car buys one now and then while somebody is playing.
- **Pays:** 1.2 times the village value **T**, into the strongbox at the stall, collected by hand. The city still pays 1.5, so driving stays better than waiting.
- **Failure:** produce that is not sold stays. Nobody steals from it in the sample.
- **Edge cases:** empty farm, no sales. Two players filling it at once are handled in order. The stall never holds more than one game day of income.

## What it does to the money of the first day

The first instalment is about 40 short after farm and three parcels (04). Three estate rounds bring 30, a bronze or silver medal and the wreck close the rest. That is welcome: it is a third way to the same sum, through curiosity. It takes real time, and the clock holds at most 5 minutes (01).

Side activities never pay more in a minute than courier work, so nobody has to do them for the money. The estate pays 10 for about a minute, the office 22 plus 3 a level for two.

## Later

Road events (a breakdown, a race challenge, a hitchhiker with a story), airstrip duels, the night race with bets, beach bar, square market, paint and tuning, one secret in each of the old regions. They use the same four kits.
