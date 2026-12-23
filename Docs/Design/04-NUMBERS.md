# Numbers

Every value is a first guess with a reason, marked **T** until a person has played it. `tools/balance.py` reprints the tables; it is seeded and gives the same result each run.

**What the checks are worth.** The player types in the script (how often they crash, how often they are on time, how much they earn) are assumptions. The script can show that a number cannot work. It cannot show that the game is fun.

## Money

| Value | Start | Range to try | Why |
| --- | --- | --- | --- |
| Farm account at the start | 30 | 0 to 60 | Unchanged from today (`FarmData`) |
| Crates ripe at the start | 6 | 4 to 8 | Six short carries from bed to pickup, about 40 s |
| Crate price, city | 14 **T** | 11 to 16 | Village pays 8. 75% more has to cover fuel and the drive |
| Parcels, base pay | 20, 24, 26 **T** | 15 to 35 | A shift at the office pays 22 plus 3 a level every 2 minutes; driving should beat standing |
| On time, undamaged | +25%, +15% **T** | 10 to 40% | Bonus is felt, base pay still counts |
| Rush delivery | 42, +14 on time **T** | 35 to 70 | Closes the gap for most, not for everyone |
| Rook's box | 130 **T** | 90 to 160 | More than twice the rush delivery. Has to tempt |
| Fine | 40 per star | | Unchanged from `PayFine` |
| First instalment | 240 **T** | 200 to 300 | About 40 above what farm and three parcels bring |
| Instalments after it | 300, then +30 a week, twelve of them **T** | +0 to +60 | See below |
| Extension, late fee | 10% | 5 to 15% | Noticed, not feared |

Result for the first instalment, 4,000 runs per type:

| Player type (assumed) | After farm and three parcels | Reaches 240 with the rush delivery | With the box and a clean escape | After an arrest |
| --- | --- | --- | --- | --- |
| Careful, often late | 200 | 76% | 100% | 160, enough for the extension |
| Average | 202 | 90% | 100% | 162, enough |
| Good | 206 | 100% | 100% | 166, enough |

So the gap is real for everybody, both ways can close it, and the worst case still leads to the extension (120), never to a dead end.

Result for the whole debt of 5,820 over 13 instalments, a game week being 144 played minutes:

| Player type | Earns in week 1 (assumed) | Instalment takes, week 1, 6, 12 |
| --- | --- | --- |
| Slow | 720 | 42%, 46%, 49% |
| Ordinary | 1,296 | 23%, 25%, 26% |
| As efficient as the test bot | 3,168 | 9%, 10%, 10% |

The bot earned 22.5 coins a minute in spring (`HANDOFF.md`), so 3,168 is its real figure and the others are guesses below it. A first draft that rose by 60 a week took 75% from slow players at the end and was dropped. An efficient player will barely feel the debt; the answer is optional early repayment and bigger dreams, not a harsher bank.

## Vehicles

| | Top speed | Acceleration | Brake | Sideways grip | Checked result |
| --- | --- | --- | --- | --- | --- |
| Old pickup (inherited) | 17 m/s, 61 km/h | 4.2 m/s² | 10 | 7.0 | 90% of top speed in 5.9 s, stops in 14 m |
| Scooter | 15 | 5.0 | 9 | 7.5 | 4.4 s, 12.5 m |
| Patrol car | 18.5 | 5.5 | 10 | 6.5 | 4.9 s, 17 m |

All **T**. The patrol car is faster on a straight and worse in a corner, so turning is always the right answer. The other vehicles keep their price, and their speed becomes the top speed they have today (car 14.7 m/s, SUV 13.7, truck 11.9), raised together only after the pickup feels right. The new road is far longer than the old map, so they will probably need it.

Fuel: the pickup burns 0.015 per metre from a tank of 100, so a tank lasts about 6.7 km, or four return trips to the city. A refill stays 12 coins.

Steering: the front wheels turn up to 34° at walking speed and 9° at top speed, on a wheelbase of 2.7 m. Handbrake halves grip for as long as it is held.

## Chase

| | First chase | Normal, one star | Why |
| --- | --- | --- | --- |
| Patrol speed on streets | 10.4 m/s | 11.8 | The pickup averages 11 through town |
| Closer than 12 m, farther than 60 m | ×0.92, ×1.08 | same | Keeps it close without catching by itself |
| Sight | 45 m, not through walls | same | About one block |
| Out of sight before the search | 4 s | 5 s | One corner is not enough, two are |
| Search | 15 s | 20 s | Double speed in a hiding place |
| Held to arrest | 4 s within 6 m | 3 s | Longer than a normal bump |

All **T**. 300 runs per type, without hiding places:

| | Gets away | Caught | Still running after 5 minutes | Middle length |
| --- | --- | --- | --- | --- |
| First, careful | 92% | 0% | 8% | 115 s |
| First, average | 93% | 0% | 7% | 94 s |
| First, good | 96% | 0% | 4% | 86 s |
| Normal, careful | 37% | 42% | 21% | 91 s |
| Normal, average | 56% | 22% | 23% | 104 s |
| Normal, good | 70% | 8% | 21% | 66 s |

Read with care. "Caught 0%" in the first chase is built in: the modelled player never stands still longer than 3.5 s and the arrest needs 4. Real people get stuck, so the real figure will be higher. Two things follow for the build:

- A first chase never lasts longer than 180 s. After that the patrol car is called away.
- A normal chase drags on in about one run in five. After 240 s the search time is halved.

## Needs during the sample

Hunger falls 0.9 and thirst 1.4 a minute today, so 15 minutes cost about 14 and 21 points of 100. A new player never reaches a warning. The restaurant offers a free meal once, to show what eating does.
