# Characters and monsters: handoff

Branch `claude/project-thread-hkg2s0`. Push only to `farangi` (private `tianola/Farangi`), never to `origin`. After the checks pass, merge `farangi/main` and `git push farangi HEAD:main` (plan 8, rule 9). Plan: `characters.md`.

## Done

- Sculpting without Blender: `Art/Cast/figure.py` (solids on bones, surface nets in numpy, bone weights), `thin.py` (quadric decimation).
- The Gatherer (the rules call it `thief`): `Art/Cast/gatherer.py`, 24 bones, about 9k triangles. Written to `Client/Assets/Gorge/Cast/Resources/Cast/gatherer.bytes` by `python Art/Cast/gatherer.py` (about a minute).
- Pure movement in `Shared/Runtime/Gorge/Cast`: skeleton pose, two-bone reach, gait by distance walked, walk and gallop on all four, poses for come, listen, wind, tug, open, hurt, miss.
- `Client/Assets/Gorge/Cast/GorgeCastBody.cs`: builds the skinned mesh at run time and poses it from `act`. `Cloth()` picks the painted `Rim/Solid` material of the plain figure: its first renderer is a bulb, which gave a flat cream figure.
- 17 tests in `Tests/Gorge/Cast`.

Pictures without Unity: `CAST_POSES=<file.json> dotnet test Tests/StorybookFarm.Tests.csproj --filter FullyQualifiedName~CastTests`, then `python Art/Cast/look.py <gatherer.bytes> out.png <file.json>`.

## Differences from the plan's file table

The movement maths is in `S/Cast` (tested with dotnet), not `C/Cast`. There is no `E/Cast` build step so far: the figure is read from Resources.

## Done since (2026-12-26)

- `GorgeRigs.Bodies` gives the `thief` its body (how to add one: plan section 8).
- Seen in the built scene with the light of the game at noon and at eight: `Client/Assets/Gorge/Editor/Cast/CastShots.cs` (`GorgeBuild.CastShots`, needs the made scene, `-gorgeShots <folder>`). 240 Unity tests and 859 rules tests pass.
- Not seen yet: the Gatherer in a played fight of the built game. The player has no mode that starts a fight.

## Step 4: Argyro and the six neighbours (2026-12-26)

- Sculpts: `Art/Cast/people.py [names]` (all seven take about 6 minutes) writes `Cast/<name>.bytes`. Human skeleton, same bone names as the Gatherer.
- Movement and stance: `Shared/Runtime/Gorge/Cast/CastPerson.cs`, tests in `Tests/Gorge/Cast/CastPersonTests.cs`. The six turn to you, reach for your elbow and close their hands on a rope at 22:00; Argyro watches your feet and offers the basket.
- In the game: `GorgeCrowd.Cast()` hangs a body on every `Back <who>` object of the made scene, hides its paper figure, and stands Argyro by the door of `houseA` (`ArgyroAt`). No other thread's file changed.
- Seen in the made scene (`GorgeBuild.CastShots`). Not seen in a played build: the reach and the ten o'clock hands up close.
- Open: tailor (15k) and roper (12.3k) are over the 12k triangle budget. Argyro has no lines or errand of her own yet (the story thread owns text).

## Next

1. The Gatherer answers the pull of the thread (coordinator, 2026-12-26): resists, is tilted by it, drops what it stole when it is cut. State from the combat rules: `foe.pull`, `foe.part`. The controls are in `farangi/main` (76e66eb).
2. Steps 5 to 10 of `characters.md` 9 and the six magic deliverables.

A portable Blender 4.5.18 exists at `E:\10-TOOLS-UTILITIES\farangi-tools\` (runs with `--background`); these scripts do not need it.

## The Gatherer and the pull of the thread (2026-12-26)

- `CastGatherer.Tugged(drawn, speed, time)`: chest hauled forward as `foe.pull` grows to `GorgeGame.TugLong`, braced back while `foe.speed` is below zero, trembling with the strain. `CastGatherer.Lost(time)`: thrown back, then folded over an empty chest.
- `GorgeCastBody` plays Lost when the rules go from `tug` to `miss` (it was won). The stolen thing is a small lit shard ("Taken") that comes out between the ribs and flies off when lost.
- Photos: `GorgeBuild.CastShots` writes cast-12-hauled.png and cast-12-lost.png. Not yet seen in a played fight (`-gorgeTug` player check).

## The Hands (2026-12-26)

- Kind `hand` now has its own body: `Art/Cast/hands.py` (43 bones, about 11k triangles), moves in `Shared/Runtime/Gorge/Cast/CastHands.cs`, hooked in `GorgeRigs.Bodies`. Five forearms walk on fingertips around a knot of cable, a sixth is held up and taps.
- Under the pull the walking fingers let go one at a time (story: "when you hold them by the wrist").
- Still plain dark figures: `horn`, `twin`, `giant`.
- `GorgeCrowd.Here` lists the townspeople near the eye each frame (position, radius, velocity), for the magic thread (`magic.md`, "Από το πλήθος και τους χαρακτήρες", item 1). Items 2 to 6 there are not done.

## The hanging town's people (2026-12-26)
- keeper, lender, carrier, daughter: sculpts in Art/Cast/people.py, moves in CastPerson. Not yet placed in the town: GorgeCrowd.Cast() only swaps paper figures named "Back <who>" and adds argyro. Where they stand is the next step (ask the hanging town level thread for spots).
- CastPerson.Breath: the town's four second cycle, on Time.time; the carrier is out of it.
- Both fight bodies show foe.lean (CastGatherer.Reeling, CastHands.Reeling).
- Next: crow, Lahaniastoi, Fysero; then magic.md items 2 to 6; then horn, twin, giant.

## Η πόλη ακούει (2026-12-27)

Ο χρήστης είπε ότι η όψη των χαρακτήρων δεν του αρέσει («δεν είναι ζωντανά και παιχνιδιάρικα»). Νέο thread φτιάχνει δείγμα με νέο στιλ. Ως τότε **δεν φτιάχνονται νέα σώματα με το Art/Cast** (horn, twin, giant περιμένουν). Τα παρακάτω μένουν χρήσιμα με οποιαδήποτε όψη.

Θέσεις: `GorgeCrowd.Stands` (από το thread της κρεμαστής πόλης). Ο καφετζής πάει στο μεγάλο τραπέζι από τις 22:00.

Τι δίνει το `GorgeCrowd` στους άλλους (ισχύει για το τελευταίο frame):
- `Here` (θέση, ακτίνα, ταχύτητα), `Trod` (θέση, έδαφος, βάρος, ποιος), `Rustled` (θέση, βάρος, ποιος), `Breathed` (στόμα, κατεύθυνση), `Returned` (όνομα, θέση).
- `GorgeCrowdView` του περνά τα συμβάντα του παιχνιδιού (`Heard`), τον άνεμο της μέρας και το έδαφος.
- Τα σώματα αντιδρούν ανά ύλη (`CastFelt`), και ό,τι κρέμεται σε κόκαλα `hang*` ακολουθεί το `GorgeWind`.

Νέο σώμα στη θέση των τωρινών, χωρίς να αλλάξουν κανόνες: ο κανόνας της κίνησης (`Shared/Runtime/Gorge/Cast`) γράφει μόνο στροφές σε ονομασμένα κόκαλα. Ένα νέο μοντέλο χρειάζεται τα ίδια ονόματα κοκάλων (hips, spine, chest, neck, head, shoulder/elbow/wrist/fingers L/R, thigh/knee/ankle/toe L/R, προαιρετικά hang0, hang1) με τους γονείς πριν από τα παιδιά. Τα `GorgeCastBody.Make(name, like)` και `ShowPerson` είναι το μόνο σημείο που διαβάζει το αρχείο του σώματος.


## Παύση (2026-12-27 05:25Z)

Ο χρήστης είπε «ola pause». Σταματήσαμε εδώ: όλη η δουλειά χαρακτήρων είναι στο main (1780fae). Τίποτα δεν τρέχει. Συνέχεια μόνο όταν το πει: νέο στιλ από το άλλο thread, μετά σώματα.
