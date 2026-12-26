# Fights handoff

2026-12-26. Steps 1 to 5 of `combat.md` section 12 are written, on `claude/project-thread-djv5fd`. A whole fight with the Gatherer plays itself in the built game. The next slice starts at step 6.

| Step | State |
| --- | --- |
| 1. A fight in every level | done |
| 2. A beat for every place | done |
| 3. Who sees and hears you | done |
| 4. Theft and the pull | done, with keys and hands |
| 5. Blows with weight | done |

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
- A foe busy with its own work calls `Notice` in its `Step`. It returns a player once the foe has made them out. `Uneasy` gives the place it is suspicious of before that. With the act `work` it notices only 40 percent as well.
- A whistle is heard about 17 m away and ends a held breath, because `GorgeNotice` watches for it.
- `HoldBreath` and `Breathe` belong to the town's magic: the rule is here, the town decides who has learned it and which button does it. `WearFace`, `Bare` and `Masked` are the same for the sea. `Whistle` asks `Masked` first.
- Every blow calls `Sounds`. `FoesLevel` (one added word in `GorgeLevels.All`; it has no ground and no sign, so `GorgeLandTests` leaves it out of the check that every level has both) carries it to the foes, so levels only call `game.Sounds` as before.
- `MayAttack` hands out turns: `Together` from the arena, one more for each friend in the level, six at most. Whoever is refused calls `Circle`.

## The Gatherer at work, and ways around walls

- A Gatherer roused without a target has work of its own (`Busy` in `GorgeFight.cs`): `work` near its home, `listen` when something makes it uneasy, `come` once it has made somebody out. It goes back to `work` after five calm seconds. Roused with a target it attacks at once, as before.
- `Toward` (`Foes/GorgeFoeWay.cs`) walks every kind around walls and blocks. It searches 16 m around the foe, one foe at a time and sixty cells a tick, and reuses its memory. A kind gets this by calling `Toward`; `Stride` alone still stops at a wall.
- `game.BeatOf(foe)` gives 0 to 1 between two beats of the place. `GorgeRigs` hands it to the body, so a foe moves with the rhythm of its level.

## One whole fight that plays itself

`GorgeDrill` (`Foes/GorgeDrill.cs`) plays a player who hides, whistles, is robbed, chases, strikes on the beat, pulls and gets the part back. Its moments are `at-work hidden heard warning robbed flees opened pulling taken-back`. `Trouble` says in words what went wrong.

For a new kind of foe:

1. Write the kind in the level's arena.
2. Copy a line of `Tests/Gorge/Foes/GorgeDrillTests.cs` with the name of the kind and a spot of the level. This needs no Unity.
3. In the built game: `Art/Gorge/play.ps1 -Mode '-gorgeFight <kind>' -Pictures <folder>`. Add `-gorgeAt <spot>` for the place and `-gorgeHour <n>` for the time of day, inside the same quotes. Without a spot it takes a telephone or a waking place in the level whose arena brings the kind, and `phone1` when there is none.

The run takes two pictures of each moment, what the player sees and both of them from the side. It checks that the kind's own body stands where the rules say, and ends with exit code 0 only when every moment came. The pull is done with a real E and a real mouse. With the Gatherer it then strikes with the hoe three times by mouse: from the right, from above and from under. A kind that does not steal never reaches `robbed` and what follows, so the check calls that wrong.

## Theft and the pull (`GorgeTheft.cs`, `GorgeTug.cs`)

- A foe takes one part: `colour.red`, `sound.steps`, `letter.2`, `face`, `breath`. `game.Missing(player)` lists them for the screen and the sound; `foe.part` says which one it wears. How much is gone stays in `Body.loss`, never above .9 from a foe.
- Verbs, all without a target: `snatch` (the thread, about a second), `pull` (a foe with act `open`, `miss` or `hurt`), `reclaim` (what lies about). `game.FightOffer(key)` says which one fits now; the shared `Offer` does not know them.
- What got away lies in the level of its kind (`game.Fallen()`), six at most for each player. `GorgeArena.Rest` lets a level choose the place, such as paint on a front.
- While somebody pulls, the body is in `Mode.Led` with `on = "foes/<id>"`. The client sends `hx, hy, lx, ly, loosed, left` exactly as for a rope, and `at` when a stroke begins. `foe.pull` goes from 0 to `TugLong`.
- A kind says `Pulls` and `Strength`, and opens itself with `Do(g, f, "open")`. The giant and the twin cannot be pulled yet; they get their own steps.

## Blows with weight (step 5)

- `GorgeSwing` moves the head of a tool on a spring behind the hand. A blow lands when the head goes through the middle, and its direction is where the head was going: `Swung.left right over thrust under`.
- The input is `holds` with `hx, hy`. A key or a tap without a stroke is still a plain blow: `GorgeBlow.Way` is null, and a plain blow never throws a foe over an edge.
- `GorgeBalance`: a blow adds to `foe.lean` (0 to 1, steadies .3 a second). At 1 the foe opens. A blow from under makes it drop what it carries, and a hard thrust, or a hard blow that opens it, can send it over an edge. A miss from above leaves the tool stuck for a moment.
- Moving the hand out from the middle only lifts the tool. The one exception is a quick jab forward. A thumb drags one way, so its tool starts drawn back on the other side.
- A kind sets `Mass` (1 is the Gatherer). Heavier ones lean and move less.
- Hands on the screen: `GorgeSwingHand` reads the left button and the mouse, the right trigger and its stick when a foe is within 3.6 m, or a thumb dragged from the button. `GorgeSwingView` draws the hoe (`tool/hoe`, made by `GorgeFightForms`), so a scene made before this needs a new `Make`.
- Two choices in the menu, `GorgeSwingHand.Press` and `.Wide`. A press runs `GorgeStroke` through the same spring. `input.wide` travels with every input and only counts for that player (`GorgePulse.Eased`).
- Over an edge (`GorgePlunge.cs`): in a level whose next one is open it falls, waits there as the mark `below.<n>` and shows itself after 25 s without other foes. Where the next one is closed it hangs on (`clings`) for at least one beat; a good blow sends it down, else it climbs back. What it carried goes where that kind is kept, so knock it out from under first. A kind says `Wanders => false` when it cannot live elsewhere.
- Network version 12 (11 is taken by rock climbing): `GorgeInput.wide`. Version 9 brought `GorgeMover.arm` is a short text, sent only while something is held.

## What a body can show

`IGorgeFoeBody.Show(FoeState f, float beat, float step)` gets the whole state. `f.act == "tug"` with `f.pull` and `f.speed` is the pull, `f.part` is what it wears, `f.lean` is how far off its balance it is. The movements belong to the characters piece.

## Not there yet

- The two menu choices (one press for a stroke, more time on the beat) are compiled and tested as rules, not yet played in the built game.
- The numbers of the pull and of the balance come from automatic hands. They need a person.
- After the heart is unplugged foes should no longer attack first (step 8).

## Watch out for

- With vsync on, the built game ran at 4 frames a second in a check that nobody watched, and at 80 with it off. `FightCheck` turns it off and logs both. Measure like this before blaming a scene.
- A green check is not enough: three lines of the first version passed for the wrong reason. Look at the pictures, and test what the blow did, not where the foe stands a second later.
- `characters.md` (`claude/project-thread-hkg2s0`) appeared after `combat.md` was written and has not been compared with it.
- Creature reasons and speech come from `story.md` 1.6 and 2.3. The freetekno Hands never tie a knot or touch a rope.
