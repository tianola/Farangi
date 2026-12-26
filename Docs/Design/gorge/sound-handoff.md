# Sound: handoff (piece 3)

Branch `sound/own-sounds` of the private `tianola/Farangi`. Update this file with every finished step, in the same commit.

## Done (last commit: see `git log -1 Art/Sound`)
- `Art/Sound/sound.py`, `footsteps.py`, `hands.py`, `levels.py`, `demo.py`, `README.md`, `provenance.json`.
- Footsteps: 17 materials of controls.md step 7, `land`/`push` (walk, run), `skid`, `drop`, 4 variants. `Client/Assets/Gorge/Sound/Footsteps/<material>/`.
- Hands: oar in/out, oarlock, ratchet, bucket splash and clank, rope grab and slip, loops for crank, rope strain, hull water. `Sound/Hands/`.
- Level air: 23 s seamless loop for farm, town, fronts, forest, stage, sea, bottom. `Sound/Levels/<level>_air.wav`. The sea file is loud on disk: play it very quietly.
- Freetekno: eight stems, 44100 Hz, 940800 samples, 180 bpm, 16 bars, kick at 49 Hz. Same order and length as `GorgeMusic` (Kick, Broken, Bass, Metal, Acid, Mental, Voices, Heart): `Sound/Levels/rave/0_kick.wav` ... `7_heart.wav`.
- Music: a 16-bar seamless theme for farm, bottom (the farm tune slower, third flattened, one note missing), town, fronts, forest, stage: `Sound/Music/<level>.wav`, made by `Art/Sound/music.py`. The sea has none on purpose. The stage theme is quiet on disk (rms .017), raise its volume in the game.
- All wavs now sit in `Client/Assets/Gorge/Sound/Resources/GorgeSound/` so `Resources.Load` finds them. Paths below `Sound/` in this file mean that folder.
- `things.py`: `Rim/<name>.wav` replaces every clip `RimSound.cs` makes (same names); `Things/` doors, latch, chest, bell, telephone, well rope, cable car, lamp, field and kitchen work; `Abilities/` hook, brush, echo, beat, stage lever, paper face; `Fight/` enemy call, hit, steal, taken back, paper follower; `Ui/`. Variants end in `_0.._n`, loops in `_loop`.
- Loader `Client/Assets/Gorge/Sound/GorgeSounds.cs`: returns null when a file is missing. Compiled alone against the Unity 6000.6.7f1 dlls (the only editor found in Unity Hub here; the project asks for 6000.7.1f1). Not yet called by the game, never run in Unity, no `.meta` files yet (commit them after the first import).
- Mood, asked by the user 2026-12-26 ("genika dark kai soyreal"): every file, music and air included, passes through `Art/Sound/mood.py`; the themes are slower, lower, on darker scales, with a drone and notes heard backwards. To remake: run the five generators again. Do not feed finished wavs through it a second time.
- Nothing has been listened to by a person yet, only measured. The user's ears decide.

## Rule for the freetekno music (one version, two sources)
The Rust/C# `GorgeMusic` makes the same eight layers from nothing. The VST stems are the authored version. The game should load a stem when its file exists and fall back to `GorgeMusic.Make(layer)` when not. Levels (`GorgeMusic.Levels`) stay the one source of truth for loudness. Do not delete either.

## Where it stopped (2026-12-26): wiring not started, Codex takes it over
`farangi/main` (0245385, piece 0 done) is merged into this branch. No client or shared code was changed for the wiring, Unity was never started and no turn in the Unity queue is held. This branch is not in `farangi/main` yet: merge it there only after the checks below pass.

The sound piece owns `Art/Sound`, `Client/Assets/Gorge/Sound`, `Rim/RimSound`, `S/GorgeMusic` (09-GORGE-PLAN.md section 8). All wiring can be done in those files:

1. `Client/Assets/Rim/RimSound.cs`, in `Add(...)`: first `Resources.Load<AudioClip>("GorgeSound/Rim/" + name)`, use it when present, else compute as now. That alone makes leaves, deep, water, moss0-2, plank, bell, hop, card, drop, creak, beast, whistle, echo, cloth, song, breath and voice audible (the Rim assembly cannot see `GorgeSounds`).
2. New `Client/Assets/Gorge/Sound/GorgeAudio.cs : GorgeLevelView` (see `Gorge/Levels/GorgeLevelView.cs`; leave `Level` null). Register it with `GorgeLook.Add(view)`, for example from a `[RuntimeInitializeOnLoadMethod]` bootstrap that finds `GorgeClient`. It then gets `Begin(look, game)`, `Show(at, step)` every frame and `Happened(e)` for every `GorgeEvent`, with no change to anybody else's file.
3. Level: `game.Place.LayerAt(p)` gives 0 farm, 1 town, 2 fronts, 3 forest, 4 stage, 5 sea, 6 bottom. The freetekno hall is separate: test `game.Place.Realms` for `Level.Id == "rave"` with `Weight(p)`. Cross-fade `GorgeSounds.Air(name)` and `GorgeSounds.Music(name)`; the sea has no music and its air plays very quietly; the stage theme needs a higher volume.
4. Freetekno: no code in the client plays `GorgeMusic` today, so the hall is silent. Play the eight `GorgeSounds.Stem(i)` together, started on the same `AudioSettings.dspTime` and aligned to the game clock (`GorgeRave.BarNow` = floor(Now / `GorgeMusic.BarTime`)). Volumes per bar come from `GorgeMusic.Levels(bar, into)`, then `GorgeMusic.Mixed(mixNow, into)`. Fall back to `GorgeMusic.Make(i)` when a stem is missing.
5. Events: `did` carries the act verb in `e.key` (sow, water, pick, fill, cook, eat, drink, put, take, sleep, buy, sell, pay, grab, ...): map to `Things/`. `GorgeLook.Happened` already calls `RimSound` for paper, turn, land, whistle, echo, lever, voice, build, caught, feed, so do not play those twice.
6. Footsteps: `GorgeLook` calls `RimSound.Step(wood, speed)` and knows only wood or not. Give `RimSound` a public hook (`Func<bool,float,bool>`) that `GorgeAudio` sets to play `GorgeSounds.Foot(material, "land", running)`. Real materials and the `foot` event of controls.md step 7 do not exist yet: they belong to the handling piece (`GorgeWalk`, `GorgeClient`, `GorgeGait`). Ask there, do not edit those files.
7. Import: set long loops and music to Vorbis, streaming (about 80 MB as PCM). The `.meta` files appear on the first Unity import: commit them, `Tools/Check-Client.ps1` fails without them.
8. Checks: compile with `dotnet` first, then `Art/Gorge/gorge.ps1 -Method Make` and `-Method Windows` (they queue for Unity by themselves), `Art/Gorge/play.ps1 -Mode -gorgeLevels`, `Tools/Check-Client.ps1`; then `git checkout -- Client/ProjectSettings Client/Assets/Settings`. Say in CHANGELOG what was checked and what was not.

Also left: listen with the user and fix what sounds wrong (`provenance.json` has the settings); combat and day/night variants of the themes if wanted.

## How the tool runs
```
py -3.13 -m venv Art/Sound/.venv   (or the uv Python 3.13)
Art/Sound/.venv/Scripts/pip install pedalboard numpy scipy soundfile mido
Art/Sound/.venv/Scripts/python Art/Sound/footsteps.py [material ...]
Art/Sound/.venv/Scripts/python Art/Sound/hands.py
Art/Sound/.venv/Scripts/python Art/Sound/things.py [rim|things|abilities|fight|ui]
Art/Sound/.venv/Scripts/python Art/Sound/levels.py [farm|town|fronts|forest|stage|sea|bottom|rave]
```
Output goes straight to `Client/Assets/Gorge/Sound/` and each file gets an entry in `provenance.json`. Run big renders in the background: they take minutes.
Instruments that load and work: MembraneSynth, GenericDrum, ClangSynth, CollidingCombSynth, EnvelopedSine, IterativeSinCluster, TrapezoidSynth, Vital. They hang or fail: CubicPadSynth, LightPadSynth (hang), ChowKick (scan failure). Always test a new plug-in in its own process with a timeout.

## Do not
- Do not edit files that section 8 of 09-GORGE-PLAN.md gives to another piece.
- No sample libraries (Kontakt, Nexus, Omnisphere) before their terms are read. No purchases. Do not touch licences, FL Studio projects or the Downloads folder.
- Push only to `tianola/Farangi`, never to `tianola/StorybookFarm`. No pull requests. One Unity at a time.
