# Fights handoff

2026-12-27. Steps 1 to 5 of `combat.md` section 12 are on main and were played in the built game. Steps 6 to 10 are only on `claude/project-thread-djv5fd`: rules, tests and pictures are written, and Unity has not built them yet. They go to main after that build. "Next: the build" below says how.

| Step | State |
| --- | --- |
| 1. A fight in every level | done |
| 2. A beat for every place | done |
| 3. Who sees and hears you | done |
| 4. Theft and the pull | done, with keys and hands |
| 5. Blows with weight | done |
| 6. Fighting in the silence | written and tested without Unity |
| 7. The last forty seconds and the twin | written and tested without Unity |
| 8. Echo, Mutes, and who walks the roads | written and tested without Unity |
| 9. The giant and the Choir | written and tested without Unity |
| 10. Players that play themselves | written and tested without Unity |
| 11 to 13. Sound clock, screen, mouse, pad and touch | not started |

## Where it stopped (2026-12-27, 07:26, the user asked for a pause)

- Everything is committed on the branch. Main has nothing of steps 6 to 10.
- The full test run on the newest merge (877cff0) was stopped before it gave a result. Run it first. The run before it, on the earlier merge 8ea5b74, had 605 of 606 passing. The one failure was the town with two Gatherers in `GorgeCurveTests`. It was fixed afterwards and that class passed 8 of 8.
- No Unity build was queued or running.

## Next: the build

The Unity turn belongs first to the new version of the game and to the sample of the new style (coordinator, 2026-12-27). After them:

1. Merge the newest `farangi/main`. Check that nobody took network number 13 (`GorgeWire.Version`). `claude/project-thread-y98yew` has 12.
2. `Art/Gorge/gorge.ps1 -Method Make`, then `-Method Windows`, with `-Raw` and `-Kit` pointing at `Artifacts/rim-source/Made` and `Artifacts/gorge-source/Kit` of the main folder. `Make` also needs the git-ignored `Client/Assets/Rim/Textures`.
3. `Art/Gorge/play.ps1` with `-Mode "-gorgeFight thief -gorgeAt phone1"`, the same at `phone3`, `-gorgeThumbs`, and `-gorgeFoes`, each with `-Pictures`. This also covers the characters' changes in 8b864ac, 074262a and c760fb6.
4. Look at every picture. Nobody has seen the rope, the noose, the cage, the heaps or the giant. `-gorgeFoes` itself has never run, so a wrong line there may be the check and not the game.
5. Restore `Client/ProjectSettings` and `Client/Assets/Settings`, run the tests, push the branch and main.

Do not edit C# in the worktree while its build waits or runs.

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
- A kind says `Pulls` and `Strength`, and opens itself with `Do(g, f, "open")`. The giant cannot be pulled yet; it gets its own step.

## Blows with weight (step 5)

- `GorgeSwing` moves the head of a tool on a spring behind the hand. A blow lands when the head goes through the middle, and its direction is where the head was going: `Swung.left right over thrust under`.
- The input is `holds` with `hx, hy`. A key or a tap without a stroke is still a plain blow: `GorgeBlow.Way` is null, and a plain blow never throws a foe over an edge.
- `GorgeBalance`: a blow adds to `foe.lean` (0 to 1, steadies .3 a second). At 1 the foe opens. A blow from under makes it drop what it carries, and a hard thrust, or a hard blow that opens it, can send it over an edge. A miss from above leaves the tool stuck for a moment.
- Moving the hand out from the middle only lifts the tool. The one exception is a quick jab forward. A thumb drags one way, so its tool starts drawn back on the other side.
- A kind sets `Mass` (1 is the Gatherer). Heavier ones lean and move less.
- Hands on the screen: `GorgeSwingHand` reads the left button and the mouse, the right trigger and its stick when a foe is within 3.6 m, or a thumb dragged from the button. `GorgeSwingView` draws the hoe (`tool/hoe`, made by `GorgeFightForms`), so a scene made before this needs a new `Make`.
- Two choices in the menu, `GorgeSwingHand.Press` and `.Wide`. A press runs `GorgeStroke` through the same spring. `input.wide` travels with every input and only counts for that player (`GorgePulse.Eased`).
- Over an edge (`GorgePlunge.cs`): in a level whose next one is open it falls, waits there as the mark `below.<n>` and shows itself after 25 s without other foes. Where the next one is closed it hangs on (`clings`) for at least one beat; a good blow sends it down, else it climbs back. What it carried goes where that kind is kept, so knock it out from under first. A kind says `Wanders => false` when it cannot live elsewhere.
- Network version 12 (11 is taken by rock climbing): `GorgeInput.wide`. Version 9 brought `GorgeMover.arm`, a short text, sent only while something is held.

## Fighting in the silence (`GorgeSilence.cs`, `GorgeCrew.cs`, step 6)

- While `rave.hush` runs, Hands push the eight sliders up one by one (`rave.up`). Five up loses it. A blow is loud there and wakes groups of dancers (`rave.taps`, bits); four groups tapping also loses it. A blow on the heart under the floor makes a fifth of the noise.
- A Hand is taken by the wrist (`wrist`) and drawn slowly: quicker than `Gentle` metres a second and it raps on the floor. `soothe` calms a group, `fader` lowers a slider at the desk.
- At the party a stolen sound is first the rhythm (`sound.rhythm`). Without it the window of a beat is 0.6 as wide, near its carrier 1.4. The others gather around the carrier.
- The rings of a Horn open its own people too (`rungFoe`). A whistle while it winds up drowns the ring, and the next one comes on the next beats.

## The last forty seconds, and the twin (`GorgePast.cs`, `GorgeTwin.cs`, step 7)

- `game.PastOf(key)` is the recorder that `combat.md` calls `GorgeTrace`; that name was already taken by the footsteps in `GorgeTreads.cs`. `Ago(20f, out var m)` gives where somebody was, what the hands held and where they went, and the blow. `Fill(tape)` makes a `GorgeTape` of it. It is for the sea's follower and the rival at the bottom as well. Nothing of it is saved.
- `Habits()` says which stroke somebody trusts, to which side they dodge and whether they feint. It is taken when they fall and kept as the mark `twin.habit.<player>`; the tape is `twin.<player>`.
- The twin walks the last steps up and down, is half a beat late, and knows every blow off the beat and the trusted stroke (`mirrorHabit`).
- Beaten, it kneels for 20 s (`kneels`). The verb `face` puts both hands on it (`foes/face`): pull and everything comes back, or hold it and open the hand and it goes free (`twin.free`, `twin.free.<player>`, `game.Freed`). What it carried is then in the chest.
- Every night it comes one level higher (`game.TwinLevel(player)`), at last to the stove in the house.
- With a friend within 6 m nobody falls at once: they kneel for 3 s (`GorgeGame.OnKnee(body)`) and the friend can `lift` them.

## The Echo and the Mutes (`GorgeEcho.cs`, `GorgeMute.cs`, step 8)

- These kinds are always known, so a level only calls `Rouse`. `Home` says where they belong.
- `echo` finds whoever keeps the same step (`game.Steady(player)`, from the last six footsteps) and loses whoever breaks it. A blow slips past it unless it listens elsewhere. That happens after any `game.Sounds(at, loud)` without a player, so a lobe with somebody's own steps needs no more than that call. A blow beside a block that looks like `trunk` is heard again after four beats.
- `mute` lies asleep with `game.Lay(at, awake)`. `foe.step` is what its face shows: 0 shut, 1 lids tremble, 2 mouth opens, 3 up. Noise wakes it, and a lamp wakes one that is at 1 or more. A good blow fells it, any other blow wakes one more, six at most. With a held breath its face can be drawn off slowly; whoever does it wears it.
- `GorgeGame.Faceless(player)` is true when friends should look like Mutes on that player's screen. Nothing draws it yet.

## Who walks the roads between the levels (`GorgeLoaded.cs`, `GorgeTied.cs`, `GorgeUnpaid.cs`, step 8)

- They come by themselves after a quiet while in a level: the porter from the town down after 70 s, `tied` from the forest down after 45 s, `unpaid` on the stage and in the sea after 100 s. `Roads` decides, once a day at most for each. The marks `road.<kind>` hold the first day they may come again.
- `tied` puts a rope around a waist (`game.Roped(player)`, kept through the night). While it holds, a fall of more than 2.6 m ends back at the edge. She pulls people out of fights at the worst time, and leaning into the taut rope gives 0.8 m more reach. Verb `unknot`: right loop, then left loop. In front of her she leaves the rope (`tied.rope`), and the roper says whose it is. A blow cuts it and she never comes again (`tied.never`).
- `unpaid` only throws a noose. Blows do nothing. Verb `hitch` ties his end to any block and he brings it down in three pulls. Verb `shift` is ten pulls beside him on `ShiftBeat` (1.6 s): he sits down and leaves his gloves (`unpaid.paid`, ropes cost less breath).
- `loaded` takes about half of what foes get away with (`game.Cage()`) and lays each thing down in its level. Verbs `mount`, `rummage`, `stow`. An unfilled gap tilts the cage and after 3 s he throws the rider off. Felled, everything drops to its level and for two days the ends of ropes and ladders between levels are walked at 0.6 of the pace (`game.Cluttered`). They never close.
- `game.Temper(kind)` is what a kind remembers, from -1 to 1, saved as `temper.<kind>`, fading by 8% a night. Liked: noticed later, warned longer, and once in every level a stolen thing is brought back (`kindly`). Disliked: noticed sooner, and one more comes at the party.
- With the heart unplugged no foe begins a fight. One that is struck answers.

## The giant and the Choir (`GorgeGiant.cs`, `GorgeChoir.cs`, step 9)

- `GorgeGiant.Pose` is a pure function and gives fist, elbow, shoulder, chest and knees. `game.PoseOf(foe)` is what the picture should put bones at. Verb `scale` at the stuck fist, then `up` climbs (`body.along`: 0 fist, 1 elbow, 2 shoulder, 3 chest).
- He jerks every four beats of the party. `twitch` comes one beat before. Whoever climbs or moves a hand at that moment is thrown off. Nobody is thrown off without a sign first.
- Screws: turn the hand at the elbow, pull at the shoulder, pull with both at the chest. `foe.part` holds the digits of those that are out, `foe.pull` how far the present one is (0 to 1). Elbow: no more ring from the fist. Shoulder: no more fist. Chest: no more stamping. Hitting the stuck fist until he falls still works.
- `game.GiantFell` says which screw was last. **The three hidden places and the body as a bridge are not in the map.** That is for the freetekno piece.
- `game.WakeChoir(at, player)` is what the forest calls when four lobes are shaken together. It throws the last eight blows of that player back; the same stroke on the beat before it lands shuts one of four mouths. Afterwards no foe takes sounds (`game.Choired`).

## Players that play themselves (`GorgeFighter.Hand`, step 10)

- `Careful`, `Hasty`, `Beginner` and `Blind`. `GorgeCurveTests` prints how often each wins of 20 seeds.
- They showed that striking blindly beat every Gatherer. Two rules changed: a blow beside the beat neither stops an arm that is coming nor counts twice within 1.6 s, and a blow within 0.7 s after one beside the beat is never a strong one. Blind now wins 0 to 4 of 20, careful 19 or 20.
- A beginner against two Gatherers wins, of 20: farm 16, town 4, fronts 14, freetekno 10, forest 15, stage 16, sea 7, bottom 3. The town is out of line because its beat is 4 s long and a thief gets away over its ramps: even `Careful` wins only 13 of 20 against two there, and 20 of 20 against one. Use one Gatherer at a time in the town. The curve of the real last fights can only be measured when the levels have them.

## Pictures of what is not a body (`GorgeFoeParts.cs`, `GorgeFightForms.cs`)

- `GorgeFoeParts` draws her rope around the waist, the noose in the air, on a wrist or on a post, the cage with as many things as `game.Cage()` holds, the heaps at `game.RoadEnds` while `game.Cluttered`, and the whole giant. The giant is loudspeakers and scaffolding, with every limb laid between the joints of `game.PoseOf`, and a crank, a lever and a red cone that come out as his screws do.
- The porter, `tied`, `unpaid`, `echo`, `mute` and `choir` are still the dark figure. Their bodies belong to the characters piece, one entry each in `GorgeRigs.Bodies`. The cage stands at `foe.at` and turns with `foe.yaw`, so any body fits under it.
- `Farangi.exe -gorgeFoes -gorgePictures folder` plays the knot, the noose, the shift, the cage, the climb on the giant and the two menu choices with a real mouse and keyboard.

## What a body can show

`IGorgeFoeBody.Show(FoeState f, float beat, float step)` gets the whole state. `f.act == "tug"` with `f.pull` and `f.speed` is the pull, `f.part` is what it wears, `f.lean` is how far off its balance it is. The movements belong to the characters piece.

## Not there yet

- The two menu choices (one press for a stroke, more time on the beat) are compiled and tested as rules, not yet played in the built game.
- Steps 6 to 10 are rules with tests. They have no sounds of their own yet, and no level rouses an `echo`, a `mute` or a `choir` so far.
- The numbers of the pull and of the balance come from automatic hands. They need a person.

## Watch out for

- With vsync on, the built game ran at 4 frames a second in a check that nobody watched, and at 80 with it off. `FightCheck` turns it off and logs both. Measure like this before blaming a scene.
- A green check is not enough: three lines of the first version passed for the wrong reason. Look at the pictures, and test what the blow did, not where the foe stands a second later.
- `characters.md` (`claude/project-thread-hkg2s0`) appeared after `combat.md` was written and has not been compared with it.
- Creature reasons and speech come from `story.md` 1.6 and 2.3. The freetekno Hands never tie a knot or touch a rope.
