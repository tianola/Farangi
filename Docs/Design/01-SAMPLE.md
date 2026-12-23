# The 15 minutes and their rules

All numbers are starting values to be tested. Reasons and paper checks are in [04-NUMBERS.md](04-NUMBERS.md).

## The day

One game hour lasts one real minute (`WorldClock.DaySeconds` = 1440), so 15 minutes run from 08:00 to about 23:00: a whole day from morning light to night.

| Real time | Clock | Place | What the player does | What they should feel |
| --- | --- | --- | --- | --- |
| 0:00 | 08:00 | Farm | Wakes. A bank letter is on the table: 240 today by 22:00. Names the farm. | "This is mine, and somebody wants it." |
| 0:45 | 08:45 | Farm | Harvests three ripe beds, replants, waters. Carries six crates to the old pickup. | Calm. Hands learn the action button. |
| 3:00 | 11:00 | Highway | First drive. 50 s to the city by the paper estimate. | Freedom, the view opens. |
| 4:15 | 12:15 | The Blue Table | Unloads the crates. The city pays 14 a crate, the village pays 8. | "The city is worth the trip." |
| 5:15 | 13:15 | Parcel depot | Nella gives three parcels with a timer each. | Rhythm, small pressure, small wins. |
| 9:00 | 17:00 | Depot | About 200 of 240. The instalment meter shows the gap. | "So close." |
| 9:20 | 17:20 | Depot and phone | **The choice.** Nella offers the rush delivery. Rook phones: one box, 130, no questions. | Temptation the player can defend either way. |
| 10:00 | 18:00 | City | Rook: the box is seen, a patrol car follows. Rush: a hard timer to the canteen and back. | Heart rate. |
| 12:30 | 20:30 | Bank machine | Pays with cash in the pocket and night falling. | Relief. |
| 13:30 | 21:30 | Highway, farm | Drives home in the dark. Lamps on at the farm. | Pride, quiet. |
| 14:30 | 22:30 | Farm | Three goals appear: now, this week, the dream. The game saves and says it is a good place to stop. | "One more day." |

### The clock never punishes a slow learner

Before the choice the story holds the clock at fixed hours until the beat is done: 11:00 at the farm, 13:00 at the restaurant, 17:00 at the depot, 18:30 at the choice. After the choice it runs freely to the 22:00 deadline, which leaves 3.5 real minutes for a trip that takes 26 s from the canteen, the farthest point of either job. So the pressure is real only once the player can handle it. The hold shifts `WorldStartUnixMs`; crops and cooldowns use their own timestamps and are not affected.

### If the player does something else

Nothing locks. A player who drives straight to the city meets the beats there, and the farm waits. The story only checks facts (crates delivered, parcels delivered, instalment paid), in any order. A player who refuses both jobs can sell more produce or ask the bank for the extension.

## The people

| Who | Job in the story | How they talk |
| --- | --- | --- |
| Nella | Runs the parcel depot. Fair, busy. | Short, always moving. "Three parcels, three doors. Don't shake the middle one." |
| Rook | Owns a dock and never says what is in a box. | Friendly, which is the worrying part. "It's a box. You like boxes." |
| Ms. Varga | Bank clerk. Follows rules, not cruel. | Exact. "Ten tonight, or we talk about the beds." |
| Sergeant Doyle | Police. Tired, dry. | "You drove past me twice. I noticed the second time." |

Texts live in the client as Greek and English tables. The server sends a text id and arguments, never a sentence.

## Mechanics

### 1. Pocket and bank

- **Purpose:** every coin earned in the city has a second half, getting it home.
- **Feeling:** a full pocket is good news and a worry.
- **Rules:** `FarmData.Coins` stays the farm's shared account. A new `ProfileData.Cash` is personal. City work pays cash. Farm market sales and existing rewards keep going to the account, so today's economy and its tests hold. Paying in is free at the bank machine (always open) and at the strongbox in the cottage. City purchases take cash first, then the account.
- **Falling:** a player who is knocked out drops all cash as a bag where they fell. The bag lasts 5 real minutes and any player of the farm can pick it up. After that it is gone.
- **Edge cases:** leaving the game keeps the cash. Falling again while a bag lies there creates a second bag; the oldest goes when there are more than three. A bag never lands inside a wall or in the river, it moves to the nearest road.
- **Works when:** in the test, players say out loud that they want to get to the bank.
- **Levers:** share dropped, bag time, number of pay-in points.

### 2. Debt

- **Purpose:** a clear reason to earn, with a date on it.
- **Rules:** the inheritance owes 5,820. The first instalment is 240. After that one instalment every game week of 6 days, starting at 300 and rising by 30. Anyone on the farm can pay, in parts, at any time.
- **Extension:** whoever has paid at least half may ask once per instalment. The rest is due two game days later with 10% on top.
- **Missed:** the bank puts a red tag on two beds. They cannot be planted until the instalment and a 10% fee are paid. It never tags more than two and never touches animals, home or savings. Crops already in a tagged bed can be harvested.
- **Freeze:** when nobody is connected, the calendar, the debt and the needs stop. On the first join `WorldStartUnixMs` and the instalment's due time move forward by the time the farm was empty, and needs restart from the join. Crops keep growing, which only helps the player.
- **Edge cases:** paying more than is owed takes only what is owed. Two players paying at once are handled one after the other by the server's lock. A second missed instalment adds to the sum but not to the tags.
- **Works when:** players can say, without opening a menu, how much they owe and by when.

### 3. Driving

- **Purpose:** the road between farm and city must be fun by itself.
- **Feeling:** an old pickup with weight. You learn to brake early.
- **Input:** throttle, brake (becomes reverse below 0.5 m/s), steering, handbrake.
- **Model:** arcade, fixed 20 steps a second, the same C# on server and client. Thrust fades to zero at top speed, steering tightens as speed drops, sideways grip has a limit, the handbrake halves it. Grass and the ford slow the car. No gears, no roll-over.
- **Collision:** the car is three circles along its length against walls, trees and other cars. A graze slides along the wall and costs speed. A head-on hit above 6 m/s stops the car for half a second, damages it and shakes the parcels. Nobody on foot is ever hurt: people jump aside, and a player on foot is pushed.
- **Breakdown:** at zero health the pickup still drives at 40% speed. At zero fuel it rolls at walking pace. Nobody gets stranded.
- **Stuck help:** wheels turning without movement for 4 s offers "put me back on the road", free, not while chased.
- **Works when:** 4 of 5 new players reach the city on touch with fewer than 5 hard hits.
- **Levers:** see the vehicle table in 04.

### 4. Courier job

- **Purpose:** the first honest city income, and a tour of the streets that matter later in the chase.
- **Rules:** three parcels, one door each, any order. Each has a base pay, 25% more if on time and 15% more if undamaged. Late still pays the base. Time allowed is the route at an easy pace plus a margin.
- **Decision:** go fast and risk the bonus for care, or the other way round.
- **Failure:** a parcel knocked three times pays half. Dropping the job costs nothing but the pay.
- **Rush delivery:** one parcel to the canteen on the highway. Pays 42, plus 14 on time.
- **Two players:** either can carry any parcel; the pay goes to the one who delivers.

### 5. Rook's box and the chase

- **Purpose:** the loudest three minutes of the sample, caused by the player's own choice.
- **Start:** taking the box at the dock starts nothing. The first officer or bystander who sees it within 20 m, or 20 s on the road, whichever comes first, raises the alarm. So nobody is caught while still reading.
- **Seen, lost, searched:** a patrol car sees up to 45 m ahead when no wall is in between. Out of sight for 4 s, it drives to the last place it saw you and searches. Out of sight for 15 s more, it gives up.
- **Hiding:** stop inside a hiding place with no patrol car watching and the search time runs at double speed. Driving in while watched does not help.
- **Knowing the streets:** alleys, the covered hall and the ford let the pickup through. Patrol cars go around.
- **Arrest:** only while the player is nearly standing (below 1.5 m/s) with a patrol car or officer within 6 m, for 4 s without a break. A ring fills on screen. Moving off cancels it.
- **Cost of an arrest:** the box, its pay and a fine of 40, taken from cash and then from the account down to zero. Any rest is added to the debt. The player is let go at the police post with the pickup beside them. Honest cash above the fine stays.
- **After an escape:** deliver to the lock-up, get 130. The star fades as stars do today.
- **No blood, no guns against people, no one is run over.**
- **Edge cases:** disconnecting during a chase ends it as an arrest only if the arrest ring was filling, otherwise the box is lost and nothing else. Entering a building with a patrol car watching does not end the chase. If the player's farm holds the box with two players, the chase follows the one who carries it.
- **Works when:** the median first chase lasts 60 to 150 s and most first-timers get away.
- **Levers:** patrol speed, sight, give-up time, arrest time.

### 6. Three goals

One line for now, one for today or this week, one dream. The first two are always on screen on foot, the dream lives in the phone. At the end of the sample the dream is picked from three: a workshop in the city, a bigger house, a second field. Picking changes the goal shown, nothing else yet.

## The psychology, and its limits

| Used | How |
| --- | --- |
| Ownership | The player names the farm before learning it can be lost |
| Closeness to a goal | The meter shows 200 of 240, not "40 missing out of 5,820" |
| Fear of loss | Cash in the pocket, never something bought with real money |
| Own choice | Two ways to the same sum, both defensible |
| A clean ending | After the instalment the game itself says this is a good place to stop |

Not used: paid chances, streaks that punish a missed day, timers that run while nobody plays, near-misses arranged by the game.

## How the sample is judged

Five people who have not seen the game, at least two of them on a phone, without help. Fixed before the test so the result cannot be argued away afterwards.

| Question | Passes | Fails, and is redone |
| --- | --- | --- |
| Do they finish? | 4 of 5 pay or get the extension within 25 minutes | 2 or more give up |
| Can they drive? | Fewer than 5 hard hits to the city | Median above 8 |
| Is the chase exciting? | 4 of 5 describe it without being asked | Median length under 40 s or over 200 s |
| Is the choice real? | Both jobs are taken at least once | All five take the same one |
| Do they want more? | 4 of 5 ask what comes next or keep playing | 2 or fewer |
| Does it run? | See the performance limits in 02 | Below them on the test phone |

## Not in the sample

Passengers, more districts, buying a shop, rush hour, weather effects on driving, more than one star, gamepad vibration, controls for consoles. The data shapes leave room for them.
